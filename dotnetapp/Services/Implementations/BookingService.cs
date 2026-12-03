using dotnetapp.Data;
using dotnetapp.Models.DTOs;
using dotnetapp.Models.Entities;
using dotnetapp.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace dotnetapp.Services.Implementations
{
    public class BookingService : IBookingService
    {
        private readonly ApplicationDbContext _context;

        public BookingService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<(bool Success, AvailableSlotsResponseDto? Data, string Message)> GetAvailableSlotsAsync(
            string massageName,
            DateOnly date,
            int? durationMinutes = null)
        {
            if (string.IsNullOrWhiteSpace(massageName))
                return (false, null, "Massage name is required to check available hours.");

            var normalized = massageName.Trim().ToLower();
            var massageType = await _context.MassageTypes
                .Include(m => m.Rates)
                .FirstOrDefaultAsync(m => m.Name.ToLower() == normalized);

            if (massageType == null)
                return (false, null, $"Massage type '{massageName}' was not found.");

            if (!massageType.IsActive)
                return (false, null, $"Massage type '{massageType.Name}' is currently inactive.");

            var activeRates = massageType.Rates.Where(r => r.IsActive).OrderBy(r => r.DurationMinutes).ToList();
            if (!activeRates.Any())
                return (false, null, $"No active duration rates configured for '{massageType.Name}'.");

            var selectedRate = durationMinutes.HasValue
                ? activeRates.FirstOrDefault(r => r.DurationMinutes == durationMinutes.Value)
                : activeRates.First();

            if (selectedRate == null)
                return (false, null, $"Duration {durationMinutes} minutes is not available for '{massageType.Name}'.");

            var dayStartUtc = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(9);  // 09:00 UTC
            var dayEndUtc = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(21);   // 21:00 UTC
            var nowUtc = DateTime.UtcNow;

            var existingBookings = await _context.Bookings
                .Where(b => b.MassageTypeId == massageType.MassageTypeId &&
                            b.Status != BookingStatuses.Cancelled &&
                            b.AppointmentStartUtc >= dayStartUtc.AddHours(-5) &&
                            b.AppointmentStartUtc <= dayEndUtc)
                .ToListAsync();

            var slots = new List<AvailableSlotDto>();
            var cursor = dayStartUtc;

            while (cursor.AddMinutes(selectedRate.DurationMinutes) <= dayEndUtc)
            {
                var slotEnd = cursor.AddMinutes(selectedRate.DurationMinutes);
                var isFutureEnough = cursor > nowUtc.AddMinutes(15);

                var overlaps = existingBookings.Any(b =>
                {
                    var bStart = DateTime.SpecifyKind(b.AppointmentStartUtc, DateTimeKind.Utc);
                    var bEnd = bStart.AddMinutes(b.DurationMinutes);
                    return cursor < bEnd && slotEnd > bStart;
                });

                if (isFutureEnough && !overlaps)
                {
                    slots.Add(new AvailableSlotDto
                    {
                        StartUtc = cursor,
                        EndUtc = slotEnd,
                        TimeLabelUtc = $"{cursor:HH:mm} - {slotEnd:HH:mm} UTC",
                        DurationMinutes = selectedRate.DurationMinutes
                    });
                }

                cursor = cursor.AddMinutes(30);
            }

            return (true, new AvailableSlotsResponseDto
            {
                MassageName = massageType.Name,
                Date = date.ToString("yyyy-MM-dd"),
                DurationMinutes = selectedRate.DurationMinutes,
                UnitPrice = selectedRate.Price,
                AvailableSlots = slots
            }, slots.Count > 0 ? "Available time slots loaded." : "No open time slots remaining for this date.");
        }

        public async Task<(bool Success, PriceQuoteResponseDto? Data, string Message)> CalculatePriceQuoteAsync(int userId, PriceQuoteRequest request)
        {
            var guestCount = request.GuestCount <= 0 ? 1 : request.GuestCount;
            if (guestCount > 20)
                return (false, null, "Maximum 20 guests allowed per booking.");

            var (rateOk, rate, rateError) = await ResolveActiveRateAsync(request.MassageName, request.DurationMinutes, request.MassageRateId);
            if (!rateOk || rate == null || rate.MassageType == null)
                return (false, null, rateError);

            var activeMembership = await GetValidUserMembershipAsync(userId, DateTime.UtcNow);
            var pricing = ComputeMembershipPricing(activeMembership, rate.Price, rate.DurationMinutes, guestCount);

            var quote = new PriceQuoteResponseDto
            {
                MassageName = rate.MassageType.Name,
                DurationMinutes = rate.DurationMinutes,
                GuestCount = guestCount,
                UnitPrice = rate.Price,
                StandardTotalPrice = rate.Price * guestCount,
                HasActiveMembership = activeMembership != null,
                MembershipPlanName = activeMembership?.MembershipPlan?.Name,
                FreeGuestCount = pricing.FreeGuests,
                PaidGuestCount = pricing.PaidGuests,
                MembershipSlotsToUse = pricing.SlotsToUse,
                MembershipMinutesToUse = pricing.MinutesToUse,
                RemainingSlotsAfterBooking = pricing.RemainingSlotsAfter,
                RemainingMinutesAfterBooking = pricing.RemainingMinutesAfter,
                PayableTotalPrice = pricing.PayableTotal,
                IsCompletelyFree = pricing.PayableTotal == 0m,
                RequiresPayment = pricing.PayableTotal > 0m,
                PricingSummary = BuildPricingSummary(guestCount, rate.Price, pricing)
            };

            return (true, quote, "Price calculated successfully.");
        }

        public async Task<(bool Success, BookingResponseDto? Data, string Message)> CreateBookingAsync(int userId, CreateBookingRequest request)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null || !user.IsVerified)
                return (false, null, "Verified user account is required to book an appointment.");

            var guestCount = request.GuestCount <= 0 ? 1 : request.GuestCount;
            if (guestCount > 20)
                return (false, null, "Maximum 20 guests allowed per booking.");

            var normalizedStart = DateTime.SpecifyKind(request.AppointmentStartUtc, DateTimeKind.Utc);
            if (normalizedStart <= DateTime.UtcNow.AddMinutes(15))
                return (false, null, "Appointment time must be at least 15 minutes in the future.");

            var (rateOk, rate, rateError) = await ResolveActiveRateAsync(request.MassageName, request.DurationMinutes, request.MassageRateId);
            if (!rateOk || rate == null || rate.MassageType == null)
                return (false, null, rateError);

            var endUtc = normalizedStart.AddMinutes(rate.DurationMinutes);

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var activeBookings = await _context.Bookings
                .Where(b => b.MassageTypeId == rate.MassageTypeId &&
                            b.Status != BookingStatuses.Cancelled)
                .ToListAsync();

            var overlaps = activeBookings.Any(b =>
            {
                var existingStart = DateTime.SpecifyKind(b.AppointmentStartUtc, DateTimeKind.Utc);
                var existingEnd = existingStart.AddMinutes(b.DurationMinutes);
                return normalizedStart < existingEnd && endUtc > existingStart;
            });

            if (overlaps)
                return (false, null, "This time slot overlaps with an existing active booking for this massage service.");

            var now = DateTime.UtcNow;
            var activeMembership = await GetValidUserMembershipAsync(userId, now);
            var pricing = ComputeMembershipPricing(activeMembership, rate.Price, rate.DurationMinutes, guestCount);

            var requiresPayment = pricing.PayableTotal > 0m;
            var initialStatus = requiresPayment ? BookingStatuses.AwaitingPayment : BookingStatuses.Confirmed;
            var paymentStatus = requiresPayment ? PaymentStatuses.PendingPayment : PaymentStatuses.Paid;

            if (!requiresPayment && activeMembership != null && pricing.FreeGuests > 0)
            {
                activeMembership.UsedSlots += pricing.SlotsToUse;
                activeMembership.UsedMinutes += pricing.MinutesToUse;

                if (activeMembership.UsedSlots >= activeMembership.TotalSlots ||
                    activeMembership.UsedMinutes >= activeMembership.TotalMinutes)
                {
                    activeMembership.IsActive = false;
                }
            }

            var booking = new Booking
            {
                UserId = userId,
                MassageTypeId = rate.MassageTypeId,
                MassageRateId = rate.MassageRateId,
                UserMembershipId = (activeMembership != null && pricing.FreeGuests > 0)
                    ? activeMembership.UserMembershipId
                    : null,
                AppointmentStartUtc = normalizedStart,
                DurationMinutes = rate.DurationMinutes,
                GuestCount = guestCount,
                FreeGuestCount = pricing.FreeGuests,
                PaidGuestCount = pricing.PaidGuests,
                MembershipSlotsUsed = pricing.SlotsToUse,
                MembershipMinutesUsed = pricing.MinutesToUse,
                UnitPrice = rate.Price,
                TotalPrice = pricing.PayableTotal,
                Status = initialStatus,
                PaymentStatus = paymentStatus,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
                CreatedAtUtc = now
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            string? orderRef = null;

            if (requiresPayment)
            {
                var method = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "UPI" : request.PaymentMethod.Trim();
                orderRef = $"ORD-BKG-{Guid.NewGuid().ToString("N")[..10].ToUpper()}";

                var payment = new PaymentTransaction
                {
                    UserId = userId,
                    Purpose = PaymentPurposes.Booking,
                    BookingId = booking.BookingId,
                    UserMembershipId = booking.UserMembershipId,
                    OrderReference = orderRef,
                    PaymentMethod = method,
                    Amount = pricing.PayableTotal,
                    Currency = "INR",
                    Status = PaymentStatuses.PendingPayment,
                    CreatedAtUtc = now
                };

                _context.PaymentTransactions.Add(payment);
                await _context.SaveChangesAsync();

                booking.PaymentId = payment.PaymentId;
                await _context.SaveChangesAsync();
            }

            await transaction.CommitAsync();

            booking.User = user;
            booking.MassageType = rate.MassageType;
            booking.MassageRate = rate;

            var dto = MapToDto(booking, orderRef);
            var msg = requiresPayment
                ? $"Booking created in AwaitingPayment status for ₹{pricing.PayableTotal:0.00}. Verify PaymentId {booking.PaymentId} to confirm."
                : $"Booking confirmed! {BuildPricingSummary(guestCount, rate.Price, pricing)}";

            return (true, dto, msg);
        }

        public async Task<List<BookingResponseDto>> GetUserBookingsAsync(int userId)
        {
            var bookings = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.MassageType)
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.AppointmentStartUtc)
                .ToListAsync();

            var paymentIds = bookings.Where(b => b.PaymentId.HasValue).Select(b => b.PaymentId!.Value).Distinct().ToList();
            var orderRefs = await _context.PaymentTransactions
                .Where(p => paymentIds.Contains(p.PaymentId))
                .ToDictionaryAsync(p => p.PaymentId, p => p.OrderReference);

            return bookings.Select(b =>
            {
                string? orderRef = b.PaymentId.HasValue && orderRefs.TryGetValue(b.PaymentId.Value, out var refVal) ? refVal : null;
                return MapToDto(b, orderRef);
            }).ToList();
        }

        public async Task<List<BookingResponseDto>> GetAllBookingsAsync(string? status = null, string? massageSearch = null)
        {
            var query = _context.Bookings
                .Include(b => b.User)
                .Include(b => b.MassageType)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(b => b.Status.ToLower() == status.Trim().ToLower());

            if (!string.IsNullOrWhiteSpace(massageSearch))
            {
                var term = massageSearch.Trim().ToLower();
                query = query.Where(b => b.MassageType != null && b.MassageType.Name.ToLower().Contains(term));
            }

            var bookings = await query.OrderByDescending(b => b.AppointmentStartUtc).ToListAsync();

            var paymentIds = bookings.Where(b => b.PaymentId.HasValue).Select(b => b.PaymentId!.Value).Distinct().ToList();
            var orderRefs = await _context.PaymentTransactions
                .Where(p => paymentIds.Contains(p.PaymentId))
                .ToDictionaryAsync(p => p.PaymentId, p => p.OrderReference);

            return bookings.Select(b =>
            {
                string? orderRef = b.PaymentId.HasValue && orderRefs.TryGetValue(b.PaymentId.Value, out var refVal) ? refVal : null;
                return MapToDto(b, orderRef);
            }).ToList();
        }

        public async Task<(bool Success, BookingResponseDto? Data, string Message)> UpdateStatusByAdminAsync(int bookingId, string newStatus)
        {
            var normalized = newStatus.Trim();
            var allowed = new[]
            {
                BookingStatuses.AwaitingPayment,
                BookingStatuses.Pending,
                BookingStatuses.Confirmed,
                BookingStatuses.Completed,
                BookingStatuses.Cancelled
            };

            var matchedStatus = allowed.FirstOrDefault(s => s.Equals(normalized, StringComparison.OrdinalIgnoreCase));
            if (matchedStatus == null)
                return (false, null, "Invalid status. Allowed values: AwaitingPayment, Pending, Confirmed, Completed, Cancelled.");

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var booking = await _context.Bookings
                .Include(b => b.User)
                .Include(b => b.MassageType)
                .FirstOrDefaultAsync(b => b.BookingId == bookingId);

            if (booking == null)
                return (false, null, "Booking not found.");

            if (booking.Status == BookingStatuses.Completed && matchedStatus != BookingStatuses.Completed)
                return (false, null, "Completed bookings cannot change status.");

            if (matchedStatus == BookingStatuses.Cancelled && booking.Status != BookingStatuses.Cancelled)
            {
                await HandleCancellationSideEffectsAsync(booking);
            }

            booking.Status = matchedStatus;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true, MapToDto(booking, null), $"Booking status updated to {matchedStatus}.");
        }

        public async Task<(bool Success, string Message)> CancelBookingByUserAsync(int userId, int bookingId)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            var booking = await _context.Bookings.FirstOrDefaultAsync(b => b.BookingId == bookingId);
            if (booking == null)
                return (false, "Booking not found.");

            if (booking.UserId != userId)
                return (false, "You can only cancel your own bookings.");

            if (booking.Status == BookingStatuses.Completed)
                return (false, "Completed bookings cannot be cancelled.");

            if (booking.Status == BookingStatuses.Cancelled)
                return (false, "Booking is already cancelled.");

            await HandleCancellationSideEffectsAsync(booking);

            booking.Status = BookingStatuses.Cancelled;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true, "Booking cancelled successfully. Any used membership quota was restored and paid amounts marked for refund.");
        }

        private async Task HandleCancellationSideEffectsAsync(Booking booking)
        {
            if (booking.Status != BookingStatuses.AwaitingPayment &&
                booking.UserMembershipId.HasValue &&
                (booking.MembershipSlotsUsed > 0 || booking.MembershipMinutesUsed > 0))
            {
                var membership = await _context.UserMemberships.FindAsync(booking.UserMembershipId.Value);
                if (membership != null)
                {
                    membership.UsedSlots = Math.Max(0, membership.UsedSlots - booking.MembershipSlotsUsed);
                    membership.UsedMinutes = Math.Max(0, membership.UsedMinutes - booking.MembershipMinutesUsed);

                    if (membership.ExpiresAtUtc > DateTime.UtcNow &&
                        membership.UsedSlots < membership.TotalSlots &&
                        membership.UsedMinutes < membership.TotalMinutes)
                    {
                        membership.IsActive = true;
                    }
                }
            }

            if (booking.PaymentId.HasValue)
            {
                var payment = await _context.PaymentTransactions.FindAsync(booking.PaymentId.Value);
                if (payment != null)
                {
                    if (payment.Status == PaymentStatuses.Paid)
                    {
                        payment.Status = PaymentStatuses.Refunded;
                        payment.RefundedAtUtc = DateTime.UtcNow;
                        booking.PaymentStatus = PaymentStatuses.Refunded;
                    }
                    else if (payment.Status == PaymentStatuses.PendingPayment)
                    {
                        payment.Status = PaymentStatuses.Failed;
                        booking.PaymentStatus = PaymentStatuses.Failed;
                    }
                }
            }
        }

        private async Task<UserMembership?> GetValidUserMembershipAsync(int userId, DateTime utcNow)
        {
            return await _context.UserMemberships
                .Include(um => um.MembershipPlan)
                .Where(um => um.UserId == userId && um.IsActive && um.ExpiresAtUtc > utcNow)
                .OrderByDescending(um => um.ExpiresAtUtc)
                .FirstOrDefaultAsync();
        }

        private async Task<(bool Success, MassageRate? Rate, string Error)> ResolveActiveRateAsync(
            string? massageName,
            int? durationMinutes,
            int? massageRateId)
        {
            if (!string.IsNullOrWhiteSpace(massageName))
            {
                var normalizedName = massageName.Trim().ToLower();
                var massageType = await _context.MassageTypes
                    .Include(m => m.Rates)
                    .FirstOrDefaultAsync(m => m.Name.ToLower() == normalizedName);

                if (massageType == null)
                    return (false, null, $"Massage type '{massageName}' was not found.");

                if (!massageType.IsActive)
                    return (false, null, $"Massage type '{massageType.Name}' is currently inactive.");

                MassageRate? rate = null;

                if (durationMinutes.HasValue)
                {
                    rate = massageType.Rates.FirstOrDefault(r =>
                        r.DurationMinutes == durationMinutes.Value && r.IsActive);

                    if (rate == null)
                        return (false, null, $"No active {durationMinutes.Value}-minute rate found for '{massageType.Name}'.");
                }
                else if (massageRateId.HasValue)
                {
                    rate = massageType.Rates.FirstOrDefault(r =>
                        r.MassageRateId == massageRateId.Value && r.IsActive);

                    if (rate == null)
                        return (false, null, $"Selected rate was not found or is inactive for '{massageType.Name}'.");
                }
                else
                {
                    return (false, null, "Provide either durationMinutes or massageRateId along with massageName.");
                }

                rate.MassageType = massageType;
                return (true, rate, string.Empty);
            }

            if (massageRateId.HasValue)
            {
                var rate = await _context.MassageRates
                    .Include(r => r.MassageType)
                    .FirstOrDefaultAsync(r => r.MassageRateId == massageRateId.Value);

                if (rate == null || rate.MassageType == null)
                    return (false, null, "Selected massage rate was not found.");

                if (!rate.MassageType.IsActive || !rate.IsActive)
                    return (false, null, "Selected massage service or duration tier is currently inactive.");

                return (true, rate, string.Empty);
            }

            return (false, null, "Provide massageName (with durationMinutes) or massageRateId.");
        }

        private static (
            int FreeGuests,
            int PaidGuests,
            int SlotsToUse,
            int MinutesToUse,
            int RemainingSlotsAfter,
            int RemainingMinutesAfter,
            decimal PayableTotal) ComputeMembershipPricing(
            UserMembership? membership,
            decimal unitPrice,
            int durationMinutes,
            int guestCount)
        {
            if (membership == null || durationMinutes <= 0)
            {
                return (0, guestCount, 0, 0, 0, 0, unitPrice * guestCount);
            }

            var slotDuration = membership.SlotDurationMinutes > 0 ? membership.SlotDurationMinutes : 10;
            var effectiveTotalMinutes = membership.TotalSlots * slotDuration;

            var availableSlots = Math.Max(0, membership.TotalSlots - membership.UsedSlots);
            var availableMinutes = Math.Max(0, effectiveTotalMinutes - membership.UsedMinutes);

            var maxGuestsByMinutes = availableMinutes / durationMinutes;
            var freeGuests = Math.Min(guestCount, Math.Min(availableSlots, maxGuestsByMinutes));
            var paidGuests = guestCount - freeGuests;

            var slotsToUse = freeGuests;
            var minutesToUse = freeGuests * durationMinutes;
            var payableTotal = paidGuests * unitPrice;

            return (
                freeGuests,
                paidGuests,
                slotsToUse,
                minutesToUse,
                availableSlots - slotsToUse,
                availableMinutes - minutesToUse,
                payableTotal
            );
        }

        private static string BuildPricingSummary(
            int guestCount,
            decimal unitPrice,
            (int FreeGuests, int PaidGuests, int SlotsToUse, int MinutesToUse, int RemainingSlotsAfter, int RemainingMinutesAfter, decimal PayableTotal) p)
        {
            if (p.PayableTotal == 0m)
            {
                return $"FREE under monthly membership ({p.FreeGuests} of {guestCount} guest(s) covered using {p.SlotsToUse} slot(s) and {p.MinutesToUse} mins; {p.RemainingSlotsAfter} slots / {p.RemainingMinutesAfter} mins remaining).";
            }

            if (p.FreeGuests > 0)
            {
                return $"{p.FreeGuests} guest(s) FREE under membership ({p.SlotsToUse} slot(s), {p.MinutesToUse} mins used) + {p.PaidGuests} paid guest(s) at ₹{unitPrice:0.00} each = ₹{p.PayableTotal:0.00}.";
            }

            return $"{guestCount} guest(s) at ₹{unitPrice:0.00} each = ₹{p.PayableTotal:0.00}.";
        }

        private static BookingResponseDto MapToDto(Booking b, string? orderReference)
        {
            var startUtc = DateTime.SpecifyKind(b.AppointmentStartUtc, DateTimeKind.Utc);
            var guestCount = b.GuestCount <= 0 ? 1 : b.GuestCount;

            return new BookingResponseDto
            {
                BookingId = b.BookingId,
                UserId = b.UserId,
                CustomerEmail = b.User?.Email ?? string.Empty,
                CustomerPhone = b.User?.PhoneNumber ?? string.Empty,
                MassageTypeId = b.MassageTypeId,
                MassageName = b.MassageType?.Name ?? string.Empty,
                MassageRateId = b.MassageRateId,
                DurationMinutes = b.DurationMinutes,
                GuestCount = guestCount,
                FreeGuestCount = b.FreeGuestCount,
                PaidGuestCount = b.PaidGuestCount,
                MembershipSlotsUsed = b.MembershipSlotsUsed,
                MembershipMinutesUsed = b.MembershipMinutesUsed,
                UnitPrice = b.UnitPrice,
                TotalPrice = b.TotalPrice,
                IsCompletelyFree = b.TotalPrice == 0m,
                Status = b.Status,
                PaymentStatus = b.PaymentStatus,
                PaymentId = b.PaymentId,
                PaymentOrderReference = orderReference,
                AppointmentStartUtc = startUtc,
                AppointmentEndUtc = startUtc.AddMinutes(b.DurationMinutes),
                Notes = b.Notes,
                CreatedAtUtc = b.CreatedAtUtc
            };
        }
    }
}