using dotnetapp.Data;
using dotnetapp.Models.DTOs;
using dotnetapp.Models.Entities;
using dotnetapp.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace dotnetapp.Services.Implementations
{
    public class MembershipService : IMembershipService
    {
        private readonly ApplicationDbContext _context;

        public MembershipService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<MembershipPlanDto>> GetPlansAsync(bool includeInactive = false, string? search = null)
        {
            var query = _context.MembershipPlans
                .Include(p => p.AllowedMassageTypes)
                    .ThenInclude(amt => amt.MassageType)
                .AsQueryable();

            if (!includeInactive)
                query = query.Where(p => p.IsActive);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(p =>
                    p.Name.ToLower().Contains(term) ||
                    p.AllowedMassageTypes.Any(amt => amt.MassageType != null && amt.MassageType.Name.ToLower().Contains(term)));

                var matched = await query
                    .OrderByDescending(p => p.Name.ToLower().StartsWith(term))
                    .ThenBy(p => p.MonthlyPrice)
                    .ToListAsync();

                return matched.Select(MapPlanToDto).ToList();
            }

            var plans = await query.OrderBy(p => p.MonthlyPrice).ToListAsync();
            return plans.Select(MapPlanToDto).ToList();
        }

        public async Task<(bool Success, MembershipPlanDto? Data, string Message)> CreatePlanAsync(CreateMembershipPlanRequest request)
        {
            var name = request.Name.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return (false, null, "Plan name is required.");

            var exists = await _context.MembershipPlans.AnyAsync(p => p.Name.ToLower() == name.ToLower());
            if (exists)
                return (false, null, $"A membership plan named '{name}' already exists.");

            var (validMassages, matchedMassages, massageError) = await ResolveMassageTypesAsync(request.MassageNames);
            if (!validMassages)
                return (false, null, massageError);

            var totalMinutes = request.TotalSlots * request.SlotDurationMinutes;

            var plan = new MembershipPlan
            {
                Name = name,
                Description = request.Description.Trim(),
                MonthlyPrice = request.MonthlyPrice,
                ValidityDays = request.ValidityDays <= 0 ? 30 : request.ValidityDays,
                TotalSlots = request.TotalSlots,
                SlotDurationMinutes = request.SlotDurationMinutes,
                TotalMinutes = totalMinutes,
                IsActive = request.IsActive,
                CreatedAtUtc = DateTime.UtcNow,
                AllowedMassageTypes = matchedMassages.Select(m => new MembershipPlanMassageType
                {
                    MassageTypeId = m.MassageTypeId,
                    MassageType = m
                }).ToList()
            };

            _context.MembershipPlans.Add(plan);
            await _context.SaveChangesAsync();

            return (true, MapPlanToDto(plan), "Membership plan created successfully.");
        }

        public async Task<(bool Success, MembershipPlanDto? Data, string Message)> UpdatePlanByNameAsync(string currentName, UpdateMembershipPlanRequest request)
        {
            var normalized = currentName.Trim().ToLower();
            var plan = await _context.MembershipPlans
                .Include(p => p.AllowedMassageTypes)
                    .ThenInclude(amt => amt.MassageType)
                .FirstOrDefaultAsync(p => p.Name.ToLower() == normalized);

            if (plan == null)
                return (false, null, $"Membership plan '{currentName}' was not found.");

            var newName = request.Name.Trim();
            var duplicate = await _context.MembershipPlans
                .AnyAsync(p => p.MembershipPlanId != plan.MembershipPlanId && p.Name.ToLower() == newName.ToLower());

            if (duplicate)
                return (false, null, $"Another membership plan already uses the name '{newName}'.");

            var (validMassages, matchedMassages, massageError) = await ResolveMassageTypesAsync(request.MassageNames);
            if (!validMassages)
                return (false, null, massageError);

            plan.Name = newName;
            plan.Description = request.Description.Trim();
            plan.MonthlyPrice = request.MonthlyPrice;
            plan.ValidityDays = request.ValidityDays <= 0 ? 30 : request.ValidityDays;
            plan.TotalSlots = request.TotalSlots;
            plan.SlotDurationMinutes = request.SlotDurationMinutes;
            plan.TotalMinutes = request.TotalSlots * request.SlotDurationMinutes;
            plan.IsActive = request.IsActive;

            _context.MembershipPlanMassageTypes.RemoveRange(plan.AllowedMassageTypes);
            plan.AllowedMassageTypes = matchedMassages.Select(m => new MembershipPlanMassageType
            {
                MembershipPlanId = plan.MembershipPlanId,
                MassageTypeId = m.MassageTypeId,
                MassageType = m
            }).ToList();

            await _context.SaveChangesAsync();
            return (true, MapPlanToDto(plan), "Membership plan updated successfully.");
        }

        public async Task<(bool Success, string Message)> DeletePlanByNameAsync(string name)
        {
            var normalized = name.Trim().ToLower();
            var plan = await _context.MembershipPlans.FirstOrDefaultAsync(p => p.Name.ToLower() == normalized);
            if (plan == null)
                return (false, $"Membership plan '{name}' was not found.");

            var hasSubscribers = await _context.UserMemberships.AnyAsync(um => um.MembershipPlanId == plan.MembershipPlanId);
            if (hasSubscribers)
            {
                plan.IsActive = false;
                await _context.SaveChangesAsync();
                return (true, $"Plan '{plan.Name}' has subscriber history and was deactivated.");
            }

            _context.MembershipPlans.Remove(plan);
            await _context.SaveChangesAsync();
            return (true, $"Membership plan '{plan.Name}' deleted successfully.");
        }

        public async Task<(bool Success, SubscribeMembershipResponseDto? Data, string Message)> InitiateSubscriptionAsync(
            int userId,
            SubscribeMembershipRequest request)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null || !user.IsVerified)
                return (false, null, "Verified user account is required to subscribe to a membership.");

            var now = DateTime.UtcNow;
            await DeactivateExpiredMembershipsAsync(now);

            var existingActive = await _context.UserMemberships
                .Include(um => um.MembershipPlan)
                    .ThenInclude(mp => mp!.AllowedMassageTypes)
                        .ThenInclude(amt => amt.MassageType)
                .FirstOrDefaultAsync(um =>
                    um.UserId == userId &&
                    um.IsActive &&
                    um.ExpiresAtUtc > now);

            if (existingActive != null)
            {
                var remSlots = Math.Max(0, existingActive.TotalSlots - existingActive.UsedSlots);
                var remMins = Math.Max(0, existingActive.TotalMinutes - existingActive.UsedMinutes);
                if (remSlots > 0 && remMins > 0)
                {
                    return (false, null,
                        $"You already have an active '{existingActive.MembershipPlan?.Name}' membership valid until {existingActive.ExpiresAtUtc:yyyy-MM-dd} with {remSlots} slots and {remMins} minutes remaining.");
                }
            }

            var normalizedPlan = request.PlanName.Trim().ToLower();
            var plan = await _context.MembershipPlans
                .Include(p => p.AllowedMassageTypes)
                    .ThenInclude(amt => amt.MassageType)
                .FirstOrDefaultAsync(p => p.Name.ToLower() == normalizedPlan);

            if (plan == null)
                return (false, null, $"Membership plan '{request.PlanName}' was not found.");

            if (!plan.IsActive)
                return (false, null, $"Membership plan '{plan.Name}' is currently inactive.");

            var totalMinutes = plan.TotalSlots * plan.SlotDurationMinutes;
            var method = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "UPI" : request.PaymentMethod.Trim();

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var subscription = new UserMembership
            {
                UserId = userId,
                MembershipPlanId = plan.MembershipPlanId,
                TotalSlots = plan.TotalSlots,
                SlotDurationMinutes = plan.SlotDurationMinutes,
                UsedSlots = 0,
                TotalMinutes = totalMinutes,
                UsedMinutes = 0,
                StartsAtUtc = now,
                ExpiresAtUtc = now.AddDays(plan.ValidityDays),
                IsActive = false,
                CreatedAtUtc = now
            };

            _context.UserMemberships.Add(subscription);
            await _context.SaveChangesAsync();

            var payment = new PaymentTransaction
            {
                UserId = userId,
                Purpose = PaymentPurposes.Membership,
                MembershipPlanId = plan.MembershipPlanId,
                UserMembershipId = subscription.UserMembershipId,
                OrderReference = $"ORD-MEM-{Guid.NewGuid().ToString("N")[..10].ToUpper()}",
                PaymentMethod = method,
                Amount = plan.MonthlyPrice,
                Currency = "INR",
                Status = PaymentStatuses.PendingPayment,
                CreatedAtUtc = now
            };

            _context.PaymentTransactions.Add(payment);
            await _context.SaveChangesAsync();

            subscription.PaymentId = payment.PaymentId;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            subscription.MembershipPlan = plan;
            subscription.User = user;

            var response = new SubscribeMembershipResponseDto
            {
                Membership = MapUserMembershipToDto(subscription, PaymentStatuses.PendingPayment),
                Payment = MapPaymentToDto(payment, user.Email)
            };

            return (true, response,
                $"Membership order created for '{plan.Name}' (₹{plan.MonthlyPrice:0.00}). Complete payment verification to activate {plan.TotalSlots} slots ({totalMinutes} mins).");
        }

        public async Task<UserMembershipDto?> GetActiveUserMembershipAsync(int userId)
        {
            var now = DateTime.UtcNow;
            await DeactivateExpiredMembershipsAsync(now);

            var active = await _context.UserMemberships
                .Include(um => um.MembershipPlan)
                    .ThenInclude(mp => mp!.AllowedMassageTypes)
                        .ThenInclude(amt => amt.MassageType)
                .Include(um => um.User)
                .Where(um => um.UserId == userId && um.IsActive && um.ExpiresAtUtc > now)
                .OrderByDescending(um => um.ExpiresAtUtc)
                .FirstOrDefaultAsync();

            if (active == null) return null;

            var payStatus = await GetPaymentStatusAsync(active.PaymentId);
            return MapUserMembershipToDto(active, payStatus);
        }

        public async Task<List<UserMembershipDto>> GetUserMembershipHistoryAsync(int userId)
        {
            var now = DateTime.UtcNow;
            await DeactivateExpiredMembershipsAsync(now);

            var list = await _context.UserMemberships
                .Include(um => um.MembershipPlan)
                    .ThenInclude(mp => mp!.AllowedMassageTypes)
                        .ThenInclude(amt => amt.MassageType)
                .Include(um => um.User)
                .Where(um => um.UserId == userId)
                .OrderByDescending(um => um.CreatedAtUtc)
                .ToListAsync();

            var paymentIds = list.Where(x => x.PaymentId.HasValue).Select(x => x.PaymentId!.Value).Distinct().ToList();
            var payments = await _context.PaymentTransactions
                .Where(p => paymentIds.Contains(p.PaymentId))
                .ToDictionaryAsync(p => p.PaymentId, p => p.Status);

            return list.Select(um =>
            {
                var status = um.PaymentId.HasValue && payments.TryGetValue(um.PaymentId.Value, out var s)
                    ? s
                    : PaymentStatuses.Paid;
                return MapUserMembershipToDto(um, status);
            }).ToList();
        }

        public async Task<List<UserMembershipDto>> GetAllUserMembershipsAsync(string? planSearch = null, bool? activeOnly = null)
        {
            var now = DateTime.UtcNow;
            await DeactivateExpiredMembershipsAsync(now);

            var query = _context.UserMemberships
                .Include(um => um.MembershipPlan)
                    .ThenInclude(mp => mp!.AllowedMassageTypes)
                        .ThenInclude(amt => amt.MassageType)
                .Include(um => um.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(planSearch))
            {
                var term = planSearch.Trim().ToLower();
                query = query.Where(um => um.MembershipPlan != null && um.MembershipPlan.Name.ToLower().Contains(term));
            }

            if (activeOnly == true)
            {
                query = query.Where(um => um.IsActive && um.ExpiresAtUtc > now);
            }

            var list = await query.OrderByDescending(um => um.CreatedAtUtc).ToListAsync();
            var paymentIds = list.Where(x => x.PaymentId.HasValue).Select(x => x.PaymentId!.Value).Distinct().ToList();
            var payments = await _context.PaymentTransactions
                .Where(p => paymentIds.Contains(p.PaymentId))
                .ToDictionaryAsync(p => p.PaymentId, p => p.Status);

            return list.Select(um =>
            {
                var status = um.PaymentId.HasValue && payments.TryGetValue(um.PaymentId.Value, out var s)
                    ? s
                    : PaymentStatuses.Paid;
                return MapUserMembershipToDto(um, status);
            }).ToList();
        }

        private async Task<(bool Success, List<MassageType> Massages, string Error)> ResolveMassageTypesAsync(List<string>? massageNames)
        {
            var cleaned = (massageNames ?? new List<string>())
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => n.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (cleaned.Count == 0)
                return (false, new List<MassageType>(), "Select at least one massage type for this membership plan.");

            var lowerNames = cleaned.Select(n => n.ToLower()).ToList();
            var found = await _context.MassageTypes
                .Where(m => lowerNames.Contains(m.Name.ToLower()))
                .ToListAsync();

            if (found.Count != cleaned.Count)
            {
                var foundSet = found.Select(f => f.Name.ToLower()).ToHashSet();
                var missing = cleaned.First(c => !foundSet.Contains(c.ToLower()));
                return (false, new List<MassageType>(), $"Massage type '{missing}' was not found.");
            }

            return (true, found.OrderBy(m => m.Name).ToList(), string.Empty);
        }

        private async Task DeactivateExpiredMembershipsAsync(DateTime utcNow)
        {
            var expired = await _context.UserMemberships
                .Where(um => um.IsActive && um.ExpiresAtUtc <= utcNow)
                .ToListAsync();

            if (expired.Count > 0)
            {
                foreach (var item in expired)
                {
                    item.IsActive = false;
                }
                await _context.SaveChangesAsync();
            }
        }

        private async Task<string> GetPaymentStatusAsync(int? paymentId)
        {
            if (!paymentId.HasValue) return PaymentStatuses.Paid;
            var p = await _context.PaymentTransactions.FindAsync(paymentId.Value);
            return p?.Status ?? PaymentStatuses.PendingPayment;
        }

        private static MembershipPlanDto MapPlanToDto(MembershipPlan p)
        {
            var totalMinutes = p.TotalSlots * p.SlotDurationMinutes;
            var allowedNames = p.AllowedMassageTypes
                .Where(amt => amt.MassageType != null)
                .Select(amt => amt.MassageType!.Name)
                .OrderBy(n => n)
                .ToList();

            return new MembershipPlanDto
            {
                MembershipPlanId = p.MembershipPlanId,
                Name = p.Name,
                Description = p.Description,
                MonthlyPrice = p.MonthlyPrice,
                ValidityDays = p.ValidityDays,
                TotalSlots = p.TotalSlots,
                SlotDurationMinutes = p.SlotDurationMinutes,
                TotalMinutes = totalMinutes,
                AllowedMassageNames = allowedNames,
                IsActive = p.IsActive
            };
        }

        private static UserMembershipDto MapUserMembershipToDto(UserMembership um, string paymentStatus)
        {
            var now = DateTime.UtcNow;
            var totalMinutes = um.TotalSlots * um.SlotDurationMinutes;
            var remSlots = Math.Max(0, um.TotalSlots - um.UsedSlots);
            var remMinutes = Math.Max(0, totalMinutes - um.UsedMinutes);
            var allowedNames = um.MembershipPlan?.AllowedMassageTypes
                .Where(amt => amt.MassageType != null)
                .Select(amt => amt.MassageType!.Name)
                .OrderBy(n => n)
                .ToList() ?? new List<string>();

            return new UserMembershipDto
            {
                UserMembershipId = um.UserMembershipId,
                UserId = um.UserId,
                CustomerEmail = um.User?.Email ?? string.Empty,
                CustomerPhone = um.User?.PhoneNumber ?? string.Empty,
                MembershipPlanId = um.MembershipPlanId,
                PlanName = um.MembershipPlan?.Name ?? string.Empty,
                AllowedMassageNames = allowedNames,
                MonthlyPrice = um.MembershipPlan?.MonthlyPrice ?? 0m,
                PaymentStatus = paymentStatus,
                TotalSlots = um.TotalSlots,
                SlotDurationMinutes = um.SlotDurationMinutes,
                UsedSlots = um.UsedSlots,
                RemainingSlots = remSlots,
                TotalMinutes = totalMinutes,
                UsedMinutes = um.UsedMinutes,
                RemainingMinutes = remMinutes,
                StartsAtUtc = DateTime.SpecifyKind(um.StartsAtUtc, DateTimeKind.Utc),
                ExpiresAtUtc = DateTime.SpecifyKind(um.ExpiresAtUtc, DateTimeKind.Utc),
                IsActive = um.IsActive && um.ExpiresAtUtc > now,
                IsExpired = um.ExpiresAtUtc <= now
            };
        }

        private static PaymentTransactionDto MapPaymentToDto(PaymentTransaction p, string email) => new()
        {
            PaymentId = p.PaymentId,
            UserId = p.UserId,
            CustomerEmail = email,
            Purpose = p.Purpose,
            UserMembershipId = p.UserMembershipId,
            BookingId = p.BookingId,
            OrderReference = p.OrderReference,
            GatewayTransactionId = p.GatewayTransactionId,
            PaymentMethod = p.PaymentMethod,
            Amount = p.Amount,
            Currency = p.Currency,
            Status = p.Status,
            CreatedAtUtc = p.CreatedAtUtc,
            PaidAtUtc = p.PaidAtUtc,
            RefundedAtUtc = p.RefundedAtUtc
        };
    }
}