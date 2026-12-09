
namespace MediCare.Data.Entities
{
    public class MedicalRecord
    {
        // Primary Key
        public int MedicalRecordId { get; set; }

        // Foreign Key
        public int AppointmentId { get; set; }

        // Medical Information
        public string? Symptoms { get; set; }

        public string Diagnosis { get; set; }
            = string.Empty;

        public string? TreatmentNotes { get; set; }

        public string? Notes { get; set; }

        // Follow-up Information
        public bool RequiresFollowUp { get; set; } = false;

        public DateOnly? FollowUpDate { get; set; }

        // Audit Information
        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation Property
        public Appointment Appointment { get; set; } = null!;
        public ICollection<MedicalDocument> Documents { get; set; }
    = new List<MedicalDocument>();
        public ICollection<Prescription> Prescriptions { get; set; }
    = new List<Prescription>();
    }
}
