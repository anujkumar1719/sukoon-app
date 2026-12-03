using System.ComponentModel.DataAnnotations;

namespace dotnetapp.Models.DTOs
{
    public class CreateMassageTypeRequest
    {
        [Required, MaxLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(600)]
        public string Description { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
    }

    public class UpdateMassageTypeRequest
    {
        [Required, MaxLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(600)]
        public string Description { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
    }

    public class CreateMassageRateRequest
    {
        [Required, MaxLength(120)]
        public string MassageName { get; set; } = string.Empty;

        [Required, Range(15, 300, ErrorMessage = "Duration must be between 15 and 300 minutes.")]
        public int DurationMinutes { get; set; }

        [Required, Range(0.01, 1000000, ErrorMessage = "Price must be greater than zero.")]
        public decimal Price { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public class UpdateMassageRateRequest
    {
        [Required, Range(15, 300, ErrorMessage = "Duration must be between 15 and 300 minutes.")]
        public int DurationMinutes { get; set; }

        [Required, Range(0.01, 1000000, ErrorMessage = "Price must be greater than zero.")]
        public decimal Price { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public class MassageRateDto
    {
        public int MassageRateId { get; set; }
        public int MassageTypeId { get; set; }
        public string MassageName { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public decimal Price { get; set; }
        public bool IsActive { get; set; }
    }

    public class MassageTypeDto
    {
        public int MassageTypeId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public List<MassageRateDto> Rates { get; set; } = new();
    }
}