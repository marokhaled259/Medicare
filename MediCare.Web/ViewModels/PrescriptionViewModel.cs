using System.ComponentModel.DataAnnotations;

namespace MediCare.Web.ViewModels;

public class PrescriptionViewModel
{
    public int AppointmentId { get; set; }
    public int? PrescriptionId { get; set; }
    public bool IsIssued { get; set; }
    public string DoctorName { get; set; } = "";
    public string? DoctorSpecialization { get; set; }
    public string PatientName { get; set; } = "";
    public int? PatientAge { get; set; }
    public string? BloodType { get; set; }
    public string? Allergies { get; set; }
    public DateTime IssuedAt { get; set; } = DateTime.Now;
    public string? ClinicalNotes { get; set; }
    [Required(ErrorMessage = "Diagnosis is required")]
    public string Diagnosis { get; set; } = "";
    public List<PrescriptionItemViewModel> Items { get; set; } = new();
}

public class PrescriptionItemViewModel
{
    public string MedicationName { get; set; } = "";
    public string Dosage { get; set; } = "";
    public string Frequency { get; set; } = "";
    public string Duration { get; set; } = "";
    public string? Instructions { get; set; }
}
