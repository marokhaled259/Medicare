using System.ComponentModel.DataAnnotations;

namespace MediCare.Web.ViewModels;

public class ProfileViewModel
{
    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty; // قراءة بس

    [Phone]
    public string? PhoneNumber { get; set; }

    [Required]
    public DateOnly DateOfBirth { get; set; }

    [Required]
    public string Gender { get; set; } = string.Empty;

    public string? Address { get; set; }
    public string? City { get; set; }
    public string? BloodType { get; set; }
    public string? Allergies { get; set; }
    public string? ChronicDiseases { get; set; }
    public string? MedicalHistory { get; set; }
    public string? EmergencyContactName { get; set; }

    [Phone]
    public string? EmergencyContactPhone { get; set; }
}