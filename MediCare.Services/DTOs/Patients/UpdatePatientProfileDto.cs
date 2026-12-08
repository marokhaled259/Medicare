using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace MediCare.Services.DTOs.Patients
{
    public class UpdatePatientProfileDto
    {
        [Required]
        public int PatientId { get; set; }

        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required.")]
        [Phone]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required]
        public DateOnly DateOfBirth { get; set; }

        [Required]
        public string Gender { get; set; } = string.Empty;

        [StringLength(250)]
        public string? Address { get; set; }

        [StringLength(100)]
        public string? City { get; set; }

        [StringLength(10)]
        public string? BloodType { get; set; }

        [StringLength(500)]
        public string? Allergies { get; set; }

        [StringLength(500)]
        public string? ChronicDiseases { get; set; }

        [StringLength(2000)]
        public string? MedicalHistory { get; set; }

        [StringLength(100)]
        public string? EmergencyContactName { get; set; }

        [Phone]
        public string? EmergencyContactPhone { get; set; }

        public IFormFile? ProfileImage { get; set; }
    }
}