using System.ComponentModel.DataAnnotations;

namespace dotnetapp.Models.DTOs
{
    public class VerifyPaymentRequest
    {
        [MaxLength(100)]
        public string? GatewayTransactionId { get; set; }

        public bool SimulateSuccess { get; set; } = true;
    }

    public class PaymentTransactionDto
    {
        public int PaymentId { get; set; }
        public int UserId { get; set; }
        public string CustomerEmail { get; set; } = string.Empty;
        public string Purpose { get; set; } = string.Empty;
        public int? UserMembershipId { get; set; }
        public int? BookingId { get; set; }
        public string OrderReference { get; set; } = string.Empty;
        public string? GatewayTransactionId { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "INR";
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? PaidAtUtc { get; set; }
        public DateTime? RefundedAtUtc { get; set; }
    }
}