
namespace MediCare.Data.Entities
{
    public class Prescription
    {
        // Primary Key
        public int PrescriptionId { get; set; }

        // Foreign Keys
        public int MedicalRecordId { get; set; }

        public int DoctorId { get; set; }

        // Prescription Information
        public string? Notes { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime IssuedAt { get; set; }
            = DateTime.UtcNow;

        // Audit Information
        public DateTime? UpdatedAt { get; set; }

        // Navigation Properties
        public MedicalRecord MedicalRecord { get; set; }
            = null!;

        public Doctor Doctor { get; set; } = null!;
        public ICollection<PrescriptionItem> Items { get; set; }
    = new List<PrescriptionItem>();
    }
}
