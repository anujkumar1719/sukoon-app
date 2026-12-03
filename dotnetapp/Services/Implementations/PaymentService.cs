using dotnetapp.Data;
using dotnetapp.Models.DTOs;
using dotnetapp.Models.Entities;
using dotnetapp.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace dotnetapp.Services.Implementations
{
    public class PaymentService : IPaymentService
    {
        private readonly ApplicationDbContext _context;

        public PaymentService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<(bool Success, PaymentTransactionDto? Data, string Message)> VerifyPaymentAsync(
            int userId,
            int paymentId,
            VerifyPaymentRequest request)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            var payment = await _context.PaymentTransactions
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.PaymentId == paymentId);

            if (payment == null)
                return (false, null, "Payment transaction not found.");

            if (payment.UserId != userId)
                return (false, null, "You can only verify your own payments.");

            if (payment.Status != PaymentStatuses.PendingPayment)
                return (false, null, $"Payment is already in '{payment.Status}' status.");

            var now = DateTime.UtcNow;
            payment.GatewayTransactionId = string.IsNullOrWhiteSpace(request.GatewayTransactionId)
                ? $"TXN-{Guid.NewGuid().ToString("N")[..12].ToUpper()}"
                : request.GatewayTransactionId.Trim();

            if (!request.SimulateSuccess)
            {
                payment.Status = PaymentStatuses.Failed;

                if (payment.Purpose == PaymentPurposes.Membership && payment.UserMembershipId.HasValue)
                {
                    var mem = await _context.UserMemberships.FindAsync(payment.UserMembershipId.Value);
                    if (mem != null) mem.IsActive = false;
                }
                else if (payment.Purpose == PaymentPurposes.Booking && payment.BookingId.HasValue)
                {
                    var booking = await _context.Bookings.FindAsync(payment.BookingId.Value);
                    if (booking != null)
                    {
                        booking.PaymentStatus = PaymentStatuses.Failed;
                        booking.Status = BookingStatuses.Cancelled;
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return (true, MapToDto(payment), "Payment marked as Failed.");
            }

            payment.Status = PaymentStatuses.Paid;
            payment.PaidAtUtc = now;

            if (payment.Purpose == PaymentPurposes.Membership && payment.UserMembershipId.HasValue)
            {
                var membership = await _context.UserMemberships.FindAsync(payment.UserMembershipId.Value);
                if (membership != null)
                {
                    membership.IsActive = true;
                    membership.StartsAtUtc = now;
                    var plan = membership.MembershipPlanId > 0
                        ? await _context.MembershipPlans.FindAsync(membership.MembershipPlanId)
                        : null;
                    var days = plan?.ValidityDays > 0 ? plan.ValidityDays : 30;
                    membership.ExpiresAtUtc = now.AddDays(days);
                }
            }
            else if (payment.Purpose == PaymentPurposes.Booking && payment.BookingId.HasValue)
            {
                var booking = await _context.Bookings.FindAsync(payment.BookingId.Value);
                if (booking != null)
                {
                    booking.PaymentStatus = PaymentStatuses.Paid;
                    booking.Status = BookingStatuses.Confirmed;

                    if (booking.UserMembershipId.HasValue &&
                        (booking.MembershipSlotsUsed > 0 || booking.MembershipMinutesUsed > 0))
                    {
                        var membership = await _context.UserMemberships.FindAsync(booking.UserMembershipId.Value);
                        if (membership != null)
                        {
                            membership.UsedSlots += booking.MembershipSlotsUsed;
                            membership.UsedMinutes += booking.MembershipMinutesUsed;

                            if (membership.UsedSlots >= membership.TotalSlots ||
                                membership.UsedMinutes >= membership.TotalMinutes)
                            {
                                membership.IsActive = false;
                            }
                        }
                    }
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return (true, MapToDto(payment), "Payment verified and completed successfully.");
        }

        public async Task<List<PaymentTransactionDto>> GetUserPaymentsAsync(int userId)
        {
            var list = await _context.PaymentTransactions
                .Include(p => p.User)
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.CreatedAtUtc)
                .ToListAsync();

            return list.Select(MapToDto).ToList();
        }

        public async Task<List<PaymentTransactionDto>> GetAllPaymentsAsync(string? status = null, string? purpose = null)
        {
            var query = _context.PaymentTransactions
                .Include(p => p.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(p => p.Status.ToLower() == status.Trim().ToLower());

            if (!string.IsNullOrWhiteSpace(purpose))
                query = query.Where(p => p.Purpose.ToLower() == purpose.Trim().ToLower());

            var list = await query.OrderByDescending(p => p.CreatedAtUtc).ToListAsync();
            return list.Select(MapToDto).ToList();
        }

        private static PaymentTransactionDto MapToDto(PaymentTransaction p) => new()
        {
            PaymentId = p.PaymentId,
            UserId = p.UserId,
            CustomerEmail = p.User?.Email ?? string.Empty,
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