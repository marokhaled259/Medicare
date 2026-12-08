
using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Reports
{
    public class RevenueFilterDto
    {
        [Required]
        public DateOnly? FromDate { get; set; }

        [Required]
        public DateOnly? ToDate { get; set; }

        [Range(1, int.MaxValue)]
        public int? DoctorId { get; set; }

        [Range(1, int.MaxValue)]
        public int? SpecializationId { get; set; }
    }
}
