using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace dotnetapp.Models.Entities
{
    public static class BookingStatuses
    {
        public const string AwaitingPayment = "AwaitingPayment";
        public const string Pending = "Pending";
        public const string Confirmed = "Confirmed";
        public const string Completed = "Completed";
        public const string Cancelled = "Cancelled";
    }

    public class Booking
    {
        [Key]
        public int BookingId { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }

        [Required]
        public int MassageTypeId { get; set; }

        [ForeignKey(nameof(MassageTypeId))]
        public MassageType? MassageType { get; set; }

        [Required]
        public int MassageRateId { get; set; }

        [ForeignKey(nameof(MassageRateId))]
        public MassageRate? MassageRate { get; set; }

        public int? UserMembershipId { get; set; }

        [ForeignKey(nameof(UserMembershipId))]
        public UserMembership? UserMembership { get; set; }

        public int? PaymentId { get; set; }

        [Required]
        public DateTime AppointmentStartUtc { get; set; }

        [Required]
        public int DurationMinutes { get; set; }

        [Required, Range(1, 20)]
        public int GuestCount { get; set; } = 1;

        [Required, Range(0, 20)]
        public int FreeGuestCount { get; set; } = 0;

        [Required, Range(0, 20)]
        public int PaidGuestCount { get; set; } = 1;

        [Required]
        public int MembershipSlotsUsed { get; set; } = 0;

        [Required]
        public int MembershipMinutesUsed { get; set; } = 0;

        [Required, Column(TypeName = "decimal(10,2)")]
        public decimal UnitPrice { get; set; }

        [Required, Column(TypeName = "decimal(10,2)")]
        public decimal TotalPrice { get; set; }

        [Required, MaxLength(25)]
        public string Status { get; set; } = BookingStatuses.Pending;

        [Required, MaxLength(25)]
        public string PaymentStatus { get; set; } = PaymentStatuses.Paid;

        [MaxLength(400)]
        public string? Notes { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}