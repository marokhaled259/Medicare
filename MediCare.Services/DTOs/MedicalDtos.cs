using System.ComponentModel.DataAnnotations;
using MediCare.Data.Enums;
using Microsoft.AspNetCore.Http;

namespace MediCare.Services.DTOs;

public class CreateMedicalRecordDto
{
    [Required] public int AppointmentId { get; set; }
    public string? Symptoms { get; set; }
    [Required, MaxLength(2000)] public string Diagnosis { get; set; } = string.Empty;
    public string? TreatmentNotes { get; set; }
    public string? Notes { get; set; }
    public bool RequiresFollowUp { get; set; }
    public DateOnly? FollowUpDate { get; set; }
}

public class UpdateMedicalRecordDto
{
    public string? Symptoms { get; set; }
    [Required, MaxLength(2000)] public string Diagnosis { get; set; } = string.Empty;
    public string? TreatmentNotes { get; set; }
    public string? Notes { get; set; }
}

public class FollowUpDto
{
    public bool RequiresFollowUp { get; set; }
    public DateOnly? FollowUpDate { get; set; }
}

public class UploadMedicalDocumentDto
{
    [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public MedicalDocumentType DocumentType { get; set; } = MedicalDocumentType.Other;
    [Required] public IFormFile File { get; set; } = null!;
}

public record MedicalDocumentDto(
    int MedicalDocumentId, string Title, string? Description, MedicalDocumentType DocumentType,
    string FileName, string ContentType, long FileSize, DateTime UploadedAt);

public record MedicalRecordDto(
    int MedicalRecordId, int AppointmentId, DateOnly AppointmentDate,
    string DoctorName, string PatientName,
    string? Symptoms, string Diagnosis, string? TreatmentNotes, string? Notes,
    bool RequiresFollowUp, DateOnly? FollowUpDate,
    DateTime CreatedAt, DateTime? UpdatedAt,
    List<MedicalDocumentDto> Documents);

public record MedicalRecordSummaryDto(
    int MedicalRecordId, int AppointmentId, DateOnly AppointmentDate,
    string DoctorName, string PatientName, string Diagnosis,
    bool RequiresFollowUp, DateOnly? FollowUpDate);
