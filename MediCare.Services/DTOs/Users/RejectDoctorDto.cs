using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Users
{
    public class RejectDoctorDto
    {
        [Required]
        public int DoctorId { get; set; }

        [Required(ErrorMessage = "Rejection reason is required.")]
        [StringLength(500)]
        public string RejectionReason { get; set; } = string.Empty;
    }
}