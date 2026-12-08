using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Auth
{
    public class RegisterDoctorDto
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

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm your password.")]
        [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Specialization is required.")]
        public int SpecializationId { get; set; }

        [Required(ErrorMessage = "License number is required.")]
        public string LicenseNumber { get; set; } = string.Empty;

        [Range(0, 60, ErrorMessage = "Years of experience must be between 0 and 60.")]
        public int YearsOfExperience { get; set; }

        [Range(0, 100000, ErrorMessage = "Invalid consultation fee.")]
        public decimal ConsultationFee { get; set; }

        [Required(ErrorMessage = "Clinic address is required.")]
        public string ClinicAddress { get; set; } = string.Empty;

        [Required(ErrorMessage = "City is required.")]
        public string City { get; set; } = string.Empty;

        public string? Bio { get; set; }
    }
}