using MediCare.Services.DTOs;
namespace MediCare.Web.ViewModels;
public record ClinicalRecordViewModel(MedicalRecordDto Record, IReadOnlyList<PrescriptionDto> Prescriptions);