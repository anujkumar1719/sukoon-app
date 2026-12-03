using System.ComponentModel.DataAnnotations;

namespace dotnetapp.Models.DTOs
{
    public class AvailableSlotDto
    {
        public DateTime StartUtc { get; set; }
        public DateTime EndUtc { get; set; }
        public string TimeLabelUtc { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
    }

    public class AvailableSlotsResponseDto
    {
        public string MassageName { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public decimal UnitPrice { get; set; }
        public List<AvailableSlotDto> AvailableSlots { get; set; } = new();
    }

    public class PriceQuoteRequest
    {
        [MaxLength(120)]
        public string? MassageName { get; set; }

        public int? MassageRateId { get; set; }

        [Range(10, 300)]
        public int? DurationMinutes { get; set; }

        [Range(1, 20)]
        public int GuestCount { get; set; } = 1;
    }

    public class PriceQuoteResponseDto
    {
        public string MassageName { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public int GuestCount { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal StandardTotalPrice { get; set; }
        public bool HasActiveMembership { get; set; }
        public string? MembershipPlanName { get; set; }
        public int FreeGuestCount { get; set; }
        public int PaidGuestCount { get; set; }
        public int MembershipSlotsToUse { get; set; }
        public int MembershipMinutesToUse { get; set; }
        public int RemainingSlotsAfterBooking { get; set; }
        public int RemainingMinutesAfterBooking { get; set; }
        public decimal PayableTotalPrice { get; set; }
        public bool IsCompletelyFree { get; set; }
        public bool RequiresPayment { get; set; }
        public string PricingSummary { get; set; } = string.Empty;
    }

    public class CreateBookingRequest
    {
        [MaxLength(120)]
        public string? MassageName { get; set; }

        public int? MassageRateId { get; set; }

        [Range(10, 300, ErrorMessage = "Duration must be between 10 and 300 minutes.")]
        public int? DurationMinutes { get; set; }

        [Range(1, 20, ErrorMessage = "Guest count must be between 1 and 20.")]
        public int GuestCount { get; set; } = 1;

        [Required]
        public DateTime AppointmentStartUtc { get; set; }

        [MaxLength(40)]
        public string PaymentMethod { get; set; } = "UPI";

        [MaxLength(400)]
        public string? Notes { get; set; }
    }

    public class UpdateBookingStatusRequest
    {
        [Required, MaxLength(25)]
        public string Status { get; set; } = string.Empty;
    }

    public class BookingResponseDto
    {
        public int BookingId { get; set; }
        public int UserId { get; set; }
        public string CustomerEmail { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public int MassageTypeId { get; set; }
        public string MassageName { get; set; } = string.Empty;
        public int MassageRateId { get; set; }
        public int DurationMinutes { get; set; }
        public int GuestCount { get; set; }
        public int FreeGuestCount { get; set; }
        public int PaidGuestCount { get; set; }
        public int MembershipSlotsUsed { get; set; }
        public int MembershipMinutesUsed { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal TotalPrice { get; set; }
        public bool IsCompletelyFree { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public int? PaymentId { get; set; }
        public string? PaymentOrderReference { get; set; }
        public DateTime AppointmentStartUtc { get; set; }
        public DateTime AppointmentEndUtc { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }
}