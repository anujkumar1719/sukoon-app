using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace dotnetapp.Models.Entities
{
    public class MembershipPlan
    {
        [Key]
        public int MembershipPlanId { get; set; }

        [Required, MaxLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(600)]
        public string Description { get; set; } = string.Empty;

        [Required, Column(TypeName = "decimal(10,2)")]
        public decimal MonthlyPrice { get; set; }

        [Required, Range(1, 365)]
        public int ValidityDays { get; set; } = 30;

        [Required, Range(1, 500)]
        public int TotalSlots { get; set; } = 10;

        [Required, Range(1, 300)]
        public int SlotDurationMinutes { get; set; } = 10;

        [Required, Range(1, 500000)]
        public int TotalMinutes { get; set; } = 100;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public ICollection<MembershipPlanMassageType> AllowedMassageTypes { get; set; } = new List<MembershipPlanMassageType>();
    }

    public class UserMembership
    {
        [Key]
        public int UserMembershipId { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }

        [Required]
        public int MembershipPlanId { get; set; }

        [ForeignKey(nameof(MembershipPlanId))]
        public MembershipPlan? MembershipPlan { get; set; }

        public int? PaymentId { get; set; }

        [Required]
        public int TotalSlots { get; set; }

        [Required]
        public int SlotDurationMinutes { get; set; }

        [Required]
        public int UsedSlots { get; set; } = 0;

        [Required]
        public int TotalMinutes { get; set; }

        [Required]
        public int UsedMinutes { get; set; } = 0;

        [Required]
        public DateTime StartsAtUtc { get; set; }

        [Required]
        public DateTime ExpiresAtUtc { get; set; }

        public bool IsActive { get; set; } = false; // Activated once payment succeeds

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        [NotMapped]
        public int RemainingSlots => Math.Max(0, TotalSlots - UsedSlots);

        [NotMapped]
        public int RemainingMinutes => Math.Max(0, TotalMinutes - UsedMinutes);
    }

    public class MembershipPlanMassageType
    {
        [Key]
        public int MembershipPlanMassageTypeId { get; set; }

        [Required]
        public int MembershipPlanId { get; set; }

        [ForeignKey(nameof(MembershipPlanId))]
        public MembershipPlan? MembershipPlan { get; set; }

        [Required]
        public int MassageTypeId { get; set; }

        [ForeignKey(nameof(MassageTypeId))]
        public MassageType? MassageType { get; set; }
    }
}