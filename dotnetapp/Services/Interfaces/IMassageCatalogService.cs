using dotnetapp.Models.DTOs;

namespace dotnetapp.Services.Interfaces
{
    public interface IMassageCatalogService
    {
        Task<List<MassageTypeDto>> GetAllMassageTypesAsync(bool includeInactive = false, string? search = null);
        Task<MassageTypeDto?> GetMassageTypeByIdAsync(int id, bool includeInactive = false);
        Task<MassageTypeDto?> GetMassageTypeByNameAsync(string name, bool includeInactive = false);

        Task<(bool Success, MassageTypeDto? Data, string Message)> CreateMassageTypeAsync(CreateMassageTypeRequest request);
        Task<(bool Success, MassageTypeDto? Data, string Message)> UpdateMassageTypeByNameAsync(string currentName, UpdateMassageTypeRequest request);
        Task<(bool Success, string Message)> DeleteMassageTypeByNameAsync(string name);

        Task<(bool Success, MassageRateDto? Data, string Message)> AddRateAsync(CreateMassageRateRequest request);
        Task<(bool Success, MassageRateDto? Data, string Message)> UpdateRateByMassageNameAsync(string massageName, int currentDurationMinutes, UpdateMassageRateRequest request);
        Task<(bool Success, string Message)> DeleteRateByMassageNameAsync(string massageName, int durationMinutes);
    }
}