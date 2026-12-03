using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace dotnetapp.Models.Entities
{
    public class MassageType
    {
        [Key]
        public int MassageTypeId { get; set; }

        [Required, MaxLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(600)]
        public string Description { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public ICollection<MassageRate> Rates { get; set; } = new List<MassageRate>();
    }

    public class MassageRate
    {
        [Key]
        public int MassageRateId { get; set; }

        [Required]
        public int MassageTypeId { get; set; }

        [ForeignKey(nameof(MassageTypeId))]
        public MassageType? MassageType { get; set; }

        [Required]
        public int DurationMinutes { get; set; }

        [Required, Column(TypeName = "decimal(10,2)")]
        public decimal Price { get; set; }

        public bool IsActive { get; set; } = true;
    }
}