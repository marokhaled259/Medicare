using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace MediCare.Services.DTOs;

// ---------- Auth ----------
public class LoginDto
{
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public class RegisterPatientDto
{
    [Required, MaxLength(150)] public string FullName { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required, MinLength(6)] public string Password { get; set; } = string.Empty;
    [Phone] public string? PhoneNumber { get; set; }
    [Required] public DateOnly DateOfBirth { get; set; }
    [Required] public string Gender { get; set; } = string.Empty;
}

public class RegisterDoctorDto
{
    [Required, MaxLength(150)] public string FullName { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required, MinLength(6)] public string Password { get; set; } = string.Empty;
    [Phone] public string? PhoneNumber { get; set; }
    [Required] public int SpecializationId { get; set; }
    [Required] public string LicenseNumber { get; set; } = string.Empty;
    [Range(0, 70)] public int YearsOfExperience { get; set; }
    [Range(0, 100000)] public decimal ConsultationFee { get; set; }
    [Required] public string ClinicAddress { get; set; } = string.Empty;
    [Required] public string City { get; set; } = string.Empty;
    public string? Bio { get; set; }
}

public record AuthUserDto(string Id, string Email, string FullName, List<string> Roles);

/// <summary>Login result: the user plus a JWT for front-ends on another domain (the cookie is also set).</summary>
public record LoginResponseDto(AuthUserDto User, string Token, DateTime ExpiresAtUtc);

// ---------- Doctors ----------
public record SpecializationDto(int SpecializationId, string Name, string? Description);

public record DoctorDto(
    int DoctorId, string FullName, string Specialization, string? Bio, decimal ConsultationFee,
    int YearsOfExperience, string ClinicAddress, string City, int AppointmentDuration,
    string ApprovalStatus, bool IsActive, string? RejectionReason);

public class UpdateDoctorProfileDto
{
    public string? Bio { get; set; }
    [Range(0, 100000)] public decimal ConsultationFee { get; set; }
    [Range(0, 70)] public int YearsOfExperience { get; set; }
    [Required] public string ClinicAddress { get; set; } = string.Empty;
    [Required] public string City { get; set; } = string.Empty;
    [Range(10, 120)] public int AppointmentDuration { get; set; } = 30;
}

public class RejectDoctorDto
{
    [Required] public string Reason { get; set; } = string.Empty;
}

public class ScheduleInputDto
{
    [Required] public DayOfWeek DayOfWeek { get; set; }
    [Required] public TimeOnly StartTime { get; set; }
    [Required] public TimeOnly EndTime { get; set; }
}
public record ScheduleDto(int DoctorScheduleId, DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime, bool IsActive);

public class VacationInputDto
{
    [Required] public DateOnly StartDate { get; set; }
    [Required] public DateOnly EndDate { get; set; }
    public string? Reason { get; set; }
}
public record VacationDto(int DoctorVacationId, DateOnly StartDate, DateOnly EndDate, string? Reason);

public class UploadCertificateDto
{
    [Required] public string CertificateName { get; set; } = string.Empty;
    [Required] public string IssuingOrganization { get; set; } = string.Empty;
    [Required] public DateOnly IssueDate { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    [Required] public IFormFile File { get; set; } = null!;
}
public record CertificateDto(
    int CertificateId, string CertificateName, string IssuingOrganization,
    DateOnly IssueDate, DateOnly? ExpiryDate, bool IsVerified, DateTime? VerifiedAt);

// ---------- Patients ----------
public class PatientProfileDto
{
    public int PatientId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    [Required] public DateOnly DateOfBirth { get; set; }
    [Required] public string Gender { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? BloodType { get; set; }
    public string? Allergies { get; set; }
    public string? ChronicDiseases { get; set; }
    public string? MedicalHistory { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }
}

// ---------- Clinic settings ----------
public class ClinicSettingDto
{
    [Required] public string ClinicName { get; set; } = "MediCare";
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public string Currency { get; set; } = "EGP";
    [Range(1, 365)] public int MaxBookingDaysInAdvance { get; set; } = 30;
    [Range(0, 168)] public int CancellationDeadlineHours { get; set; } = 24;
    [Range(0, 168)] public int RescheduleDeadlineHours { get; set; } = 24;
    [Range(1, 168)] public int ReminderHoursBeforeAppointment { get; set; } = 24;
    public bool AllowOnlineAppointments { get; set; }
    public bool AllowPatientCancellation { get; set; } = true;
    public bool AllowPatientRescheduling { get; set; } = true;
    public bool MaintenanceMode { get; set; }
}
