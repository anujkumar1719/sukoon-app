using dotnetapp.Data;
using dotnetapp.Models.DTOs;
using dotnetapp.Models.Entities;
using dotnetapp.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace dotnetapp.Services.Implementations
{
    public class MassageCatalogService : IMassageCatalogService
    {
        private readonly ApplicationDbContext _context;

        public MassageCatalogService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<MassageTypeDto>> GetAllMassageTypesAsync(bool includeInactive = false, string? search = null)
        {
            var query = _context.MassageTypes
                .Include(m => m.Rates)
                .AsQueryable();

            if (!includeInactive)
            {
                query = query.Where(m => m.IsActive);
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(m => m.Name.ToLower().Contains(term));

                var matched = await query
                    .OrderByDescending(m => m.Name.ToLower().StartsWith(term))
                    .ThenBy(m => m.Name)
                    .ToListAsync();

                return matched.Select(m => MapToDto(m, includeInactive)).ToList();
            }

            var types = await query.OrderBy(m => m.Name).ToListAsync();
            return types.Select(m => MapToDto(m, includeInactive)).ToList();
        }

        public async Task<MassageTypeDto?> GetMassageTypeByIdAsync(int id, bool includeInactive = false)
        {
            var type = await _context.MassageTypes
                .Include(m => m.Rates)
                .FirstOrDefaultAsync(m => m.MassageTypeId == id);

            if (type == null) return null;
            if (!includeInactive && !type.IsActive) return null;

            return MapToDto(type, includeInactive);
        }

        public async Task<MassageTypeDto?> GetMassageTypeByNameAsync(string name, bool includeInactive = false)
        {
            var normalized = name.Trim().ToLower();
            var type = await _context.MassageTypes
                .Include(m => m.Rates)
                .FirstOrDefaultAsync(m => m.Name.ToLower() == normalized);

            if (type == null) return null;
            if (!includeInactive && !type.IsActive) return null;

            return MapToDto(type, includeInactive);
        }

        public async Task<(bool Success, MassageTypeDto? Data, string Message)> CreateMassageTypeAsync(CreateMassageTypeRequest request)
        {
            var name = request.Name.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return (false, null, "Massage name is required.");

            var exists = await _context.MassageTypes.AnyAsync(m => m.Name.ToLower() == name.ToLower());
            if (exists)
                return (false, null, "A massage type with this name already exists.");

            var entity = new MassageType
            {
                Name = name,
                Description = request.Description.Trim(),
                IsActive = request.IsActive,
                CreatedAtUtc = DateTime.UtcNow
            };

            _context.MassageTypes.Add(entity);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return (false, null, "A massage type with this name already exists.");
            }

            return (true, MapToDto(entity, true), "Massage type created successfully.");
        }

        public async Task<(bool Success, MassageTypeDto? Data, string Message)> UpdateMassageTypeByNameAsync(string currentName, UpdateMassageTypeRequest request)
        {
            var normalizedCurrent = currentName.Trim().ToLower();
            var entity = await _context.MassageTypes
                .Include(m => m.Rates)
                .FirstOrDefaultAsync(m => m.Name.ToLower() == normalizedCurrent);

            if (entity == null)
                return (false, null, $"Massage type '{currentName}' was not found.");

            var newName = request.Name.Trim();
            if (string.IsNullOrWhiteSpace(newName))
                return (false, null, "Massage name is required.");

            var duplicateName = await _context.MassageTypes
                .AnyAsync(m => m.MassageTypeId != entity.MassageTypeId && m.Name.ToLower() == newName.ToLower());

            if (duplicateName)
                return (false, null, $"Another massage type already uses the name '{newName}'.");

            entity.Name = newName;
            entity.Description = request.Description.Trim();
            entity.IsActive = request.IsActive;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return (false, null, $"Another massage type already uses the name '{newName}'.");
            }

            return (true, MapToDto(entity, true), "Massage type updated successfully.");
        }

        public async Task<(bool Success, string Message)> DeleteMassageTypeByNameAsync(string name)
        {
            var normalized = name.Trim().ToLower();
            var entity = await _context.MassageTypes
                .FirstOrDefaultAsync(m => m.Name.ToLower() == normalized);

            if (entity == null)
                return (false, $"Massage type '{name}' was not found.");

            _context.MassageTypes.Remove(entity);
            await _context.SaveChangesAsync();
            return (true, $"Massage type '{entity.Name}' deleted successfully.");
        }

        public async Task<(bool Success, MassageRateDto? Data, string Message)> AddRateAsync(CreateMassageRateRequest request)
        {
            var normalizedName = request.MassageName.Trim().ToLower();
            var massageType = await _context.MassageTypes
                .FirstOrDefaultAsync(m => m.Name.ToLower() == normalizedName);

            if (massageType == null)
                return (false, null, $"Massage type '{request.MassageName}' was not found.");

            var duplicateDuration = await _context.MassageRates
                .AnyAsync(r => r.MassageTypeId == massageType.MassageTypeId && r.DurationMinutes == request.DurationMinutes);

            if (duplicateDuration)
                return (false, null, $"A rate for {request.DurationMinutes} minutes already exists for '{massageType.Name}'.");

            var rate = new MassageRate
            {
                MassageTypeId = massageType.MassageTypeId,
                DurationMinutes = request.DurationMinutes,
                Price = request.Price,
                IsActive = request.IsActive
            };

            _context.MassageRates.Add(rate);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return (false, null, $"A rate for {request.DurationMinutes} minutes already exists for '{massageType.Name}'.");
            }

            return (true, MapRateToDto(rate, massageType.Name), "Massage rate added successfully.");
        }

        public async Task<(bool Success, MassageRateDto? Data, string Message)> UpdateRateByMassageNameAsync(
            string massageName,
            int currentDurationMinutes,
            UpdateMassageRateRequest request)
        {
            var normalizedName = massageName.Trim().ToLower();
            var massageType = await _context.MassageTypes
                .Include(m => m.Rates)
                .FirstOrDefaultAsync(m => m.Name.ToLower() == normalizedName);

            if (massageType == null)
                return (false, null, $"Massage type '{massageName}' was not found.");

            var rate = massageType.Rates.FirstOrDefault(r => r.DurationMinutes == currentDurationMinutes);
            if (rate == null)
                return (false, null, $"No {currentDurationMinutes}-minute rate found for '{massageType.Name}'.");

            var duplicateDuration = massageType.Rates.Any(r =>
                r.MassageRateId != rate.MassageRateId &&
                r.DurationMinutes == request.DurationMinutes);

            if (duplicateDuration)
                return (false, null, $"Another {request.DurationMinutes}-minute rate already exists for '{massageType.Name}'.");

            rate.DurationMinutes = request.DurationMinutes;
            rate.Price = request.Price;
            rate.IsActive = request.IsActive;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return (false, null, $"Another {request.DurationMinutes}-minute rate already exists for '{massageType.Name}'.");
            }

            return (true, MapRateToDto(rate, massageType.Name), "Massage rate updated successfully.");
        }

        public async Task<(bool Success, string Message)> DeleteRateByMassageNameAsync(string massageName, int durationMinutes)
        {
            var normalizedName = massageName.Trim().ToLower();
            var massageType = await _context.MassageTypes
                .Include(m => m.Rates)
                .FirstOrDefaultAsync(m => m.Name.ToLower() == normalizedName);

            if (massageType == null)
                return (false, $"Massage type '{massageName}' was not found.");

            var rate = massageType.Rates.FirstOrDefault(r => r.DurationMinutes == durationMinutes);
            if (rate == null)
                return (false, $"No {durationMinutes}-minute rate found for '{massageType.Name}'.");

            _context.MassageRates.Remove(rate);
            await _context.SaveChangesAsync();
            return (true, $"{durationMinutes}-minute rate for '{massageType.Name}' deleted successfully.");
        }

        private static MassageTypeDto MapToDto(MassageType m, bool includeInactiveRates)
        {
            var rates = includeInactiveRates
                ? m.Rates
                : m.Rates.Where(r => r.IsActive);

            return new MassageTypeDto
            {
                MassageTypeId = m.MassageTypeId,
                Name = m.Name,
                Description = m.Description,
                IsActive = m.IsActive,
                Rates = rates.OrderBy(r => r.DurationMinutes)
                             .Select(r => MapRateToDto(r, m.Name))
                             .ToList()
            };
        }

        private static MassageRateDto MapRateToDto(MassageRate r, string massageName) => new()
        {
            MassageRateId = r.MassageRateId,
            MassageTypeId = r.MassageTypeId,
            MassageName = massageName,
            DurationMinutes = r.DurationMinutes,
            Price = r.Price,
            IsActive = r.IsActive
        };
    }
}