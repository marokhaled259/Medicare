using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Users
{
    public class InviteDoctorDto
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required.")]
        [Phone]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required]
        public int SpecializationId { get; set; }

        [Required]
        public string LicenseNumber { get; set; } = string.Empty;

        [Range(0, 60)]
        public int YearsOfExperience { get; set; }

        [Range(0, 100000)]
        public decimal ConsultationFee { get; set; }

        [Required]
        public string ClinicAddress { get; set; } = string.Empty;

        [Required]
        public string City { get; set; } = string.Empty;
    }
}