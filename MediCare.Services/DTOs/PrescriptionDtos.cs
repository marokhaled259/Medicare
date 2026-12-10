using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs;

public class PrescriptionItemInputDto
{
    [Required, MaxLength(200)] public string MedicationName { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string Dosage { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string Frequency { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string Duration { get; set; } = string.Empty;
    [MaxLength(1000)] public string? Instructions { get; set; }
}

public class CreatePrescriptionDto
{
    [Required] public int MedicalRecordId { get; set; }
    [MaxLength(2000)] public string? Notes { get; set; }
    [Required, MinLength(1)] public List<PrescriptionItemInputDto> Items { get; set; } = new();
}

public record PrescriptionItemDto(
    int PrescriptionItemId, string MedicationName, string Dosage,
    string Frequency, string Duration, string? Instructions);

public record PrescriptionDto(
    int PrescriptionId, int MedicalRecordId, string DoctorName, string PatientName,
    string? Notes, bool IsActive, DateTime IssuedAt, DateTime? UpdatedAt,
    List<PrescriptionItemDto> Items);
