using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace dotnetapp.Models.Entities
{
    public static class PaymentPurposes
    {
        public const string Membership = "Membership";
        public const string Booking = "Booking";
    }

    public static class PaymentStatuses
    {
        public const string PendingPayment = "PendingPayment";
        public const string Paid = "Paid";
        public const string Failed = "Failed";
        public const string Refunded = "Refunded";
    }

    public class PaymentTransaction
    {
        [Key]
        public int PaymentId { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }

        [Required, MaxLength(30)]
        public string Purpose { get; set; } = string.Empty; // Membership | Booking

        public int? MembershipPlanId { get; set; }

        public int? UserMembershipId { get; set; }

        public int? BookingId { get; set; }

        [Required, MaxLength(80)]
        public string OrderReference { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? GatewayTransactionId { get; set; }

        [Required, MaxLength(40)]
        public string PaymentMethod { get; set; } = "UPI"; // UPI | Card | NetBanking

        [Required, Column(TypeName = "decimal(10,2)")]
        public decimal Amount { get; set; }

        [Required, MaxLength(10)]
        public string Currency { get; set; } = "INR";

        [Required, MaxLength(30)]
        public string Status { get; set; } = PaymentStatuses.PendingPayment;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public DateTime? PaidAtUtc { get; set; }

        public DateTime? RefundedAtUtc { get; set; }
    }
}