using System.ComponentModel.DataAnnotations;

namespace dotnetapp.Models.DTOs
{
    public class CreateMembershipPlanRequest
    {
        [Required, MaxLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(600)]
        public string Description { get; set; } = string.Empty;

        [Required, Range(0.01, 1000000, ErrorMessage = "Monthly price must be greater than zero.")]
        public decimal MonthlyPrice { get; set; }

        [Range(1, 365)]
        public int ValidityDays { get; set; } = 30;

        [Required, Range(1, 500)]
        public int TotalSlots { get; set; }

        [Required, Range(1, 300)]
        public int SlotDurationMinutes { get; set; }

        [Required, MinLength(1, ErrorMessage = "Select at least one massage type for this membership plan.")]
        public List<string> MassageNames { get; set; } = new();

        public bool IsActive { get; set; } = true;
    }

    public class UpdateMembershipPlanRequest
    {
        [Required, MaxLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(600)]
        public string Description { get; set; } = string.Empty;

        [Required, Range(0.01, 1000000)]
        public decimal MonthlyPrice { get; set; }

        [Range(1, 365)]
        public int ValidityDays { get; set; } = 30;

        [Required, Range(1, 500)]
        public int TotalSlots { get; set; }

        [Required, Range(1, 300)]
        public int SlotDurationMinutes { get; set; }

        [Required, MinLength(1, ErrorMessage = "Select at least one massage type for this membership plan.")]
        public List<string> MassageNames { get; set; } = new();

        public bool IsActive { get; set; } = true;
    }

    public class SubscribeMembershipRequest
    {
        [Required, MaxLength(120)]
        public string PlanName { get; set; } = string.Empty;

        [MaxLength(40)]
        public string PaymentMethod { get; set; } = "UPI";
    }

    public class MembershipPlanDto
    {
        public int MembershipPlanId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal MonthlyPrice { get; set; }
        public int ValidityDays { get; set; }
        public int TotalSlots { get; set; }
        public int SlotDurationMinutes { get; set; }
        public int TotalMinutes { get; set; }
        public List<string> AllowedMassageNames { get; set; } = new();
        public bool IsActive { get; set; }
    }

    public class UserMembershipDto
    {
        public int UserMembershipId { get; set; }
        public int UserId { get; set; }
        public string CustomerEmail { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public int MembershipPlanId { get; set; }
        public string PlanName { get; set; } = string.Empty;
        public List<string> AllowedMassageNames { get; set; } = new();
        public decimal MonthlyPrice { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public int TotalSlots { get; set; }
        public int SlotDurationMinutes { get; set; }
        public int UsedSlots { get; set; }
        public int RemainingSlots { get; set; }
        public int TotalMinutes { get; set; }
        public int UsedMinutes { get; set; }
        public int RemainingMinutes { get; set; }
        public DateTime StartsAtUtc { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
        public bool IsActive { get; set; }
        public bool IsExpired { get; set; }
    }

    public class SubscribeMembershipResponseDto
    {
        public UserMembershipDto Membership { get; set; } = new();
        public PaymentTransactionDto Payment { get; set; } = new();
    }
}