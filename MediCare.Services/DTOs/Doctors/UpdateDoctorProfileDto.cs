using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace MediCare.Services.DTOs.Doctors
{
    public class UpdateDoctorProfileDto
    {
        [Required]
        public int DoctorId { get; set; }

        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required.")]
        [Phone]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Specialization is required.")]
        public int SpecializationId { get; set; }

        [StringLength(1000)]
        public string? Bio { get; set; }

        [Range(0, 100000)]
        public decimal ConsultationFee { get; set; }

        [Range(0, 60)]
        public int YearsOfExperience { get; set; }

        [Required]
        [StringLength(250)]
        public string ClinicAddress { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string City { get; set; } = string.Empty;

        [Range(10, 120, ErrorMessage = "Appointment duration must be between 10 and 120 minutes.")]
        public int AppointmentDuration { get; set; } = 30;

        public IFormFile? ProfileImage { get; set; }
    }
}