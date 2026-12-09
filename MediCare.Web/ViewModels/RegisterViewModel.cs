using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.ViewModels;

/// One form for both account types. Role is whitelisted in Validate(): only "Patient" or "Doctor" can ever be registered here (never "Admin").
public class RegisterViewModel : IValidatableObject
{
    public const string PatientRole = "Patient";
    public const string DoctorRole = "Doctor";

    public string Role { get; set; } = PatientRole;

    [Required(ErrorMessage = "Enter your full name."), StringLength(100), Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Enter your email."), EmailAddress(ErrorMessage = "Enter a valid email address.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Choose a password."), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Confirm your password."), DataType(DataType.Password), Display(Name = "Confirm password")]
    [Compare(nameof(Password), ErrorMessage = "The passwords don’t match.")]
    public string ConfirmPassword { get; set; } = "";

    // Patient (Patients.DateOfBirth is NOT nullable, so the form must ask for it)
    [DataType(DataType.Date), Display(Name = "Date of birth")]
    public DateTime? DateOfBirth { get; set; }

    // Doctor
    [Display(Name = "Specialty")] public int? SpecializationId { get; set; }
    [StringLength(50), Display(Name = "License number")] public string? LicenseNumber { get; set; }
    [StringLength(80)] public string? City { get; set; }

    [ValidateNever] public IEnumerable<SelectListItem> Specializations { get; set; } = Array.Empty<SelectListItem>();

    public IEnumerable<ValidationResult> Validate(ValidationContext ctx)
    {
        if (Role != PatientRole && Role != DoctorRole)
        {
            yield return new ValidationResult("Choose Patient or Doctor.", new[] { nameof(Role) });
            yield break;
        }
        if (Role == PatientRole)
        {
            if (DateOfBirth is null)
                yield return new ValidationResult("Enter your date of birth.", new[] { nameof(DateOfBirth) });
            else if (DateOfBirth.Value.Date > DateTime.Today || DateOfBirth.Value.Year < 1900)
                yield return new ValidationResult("Enter a valid date of birth.", new[] { nameof(DateOfBirth) });
        }
        else
        {
            if (SpecializationId is null)
                yield return new ValidationResult("Choose your specialty.", new[] { nameof(SpecializationId) });
            if (string.IsNullOrWhiteSpace(LicenseNumber))
                yield return new ValidationResult("Enter your license number.", new[] { nameof(LicenseNumber) });
        }
    }
}
