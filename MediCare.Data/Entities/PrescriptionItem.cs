
namespace MediCare.Data.Entities
{
    public class PrescriptionItem
    {
        // Primary Key
        public int PrescriptionItemId { get; set; }

        // Foreign Key
        public int PrescriptionId { get; set; }

        // Medication Information
        public string MedicationName { get; set; }
            = string.Empty;

        public string Dosage { get; set; }
            = string.Empty;

        public string Frequency { get; set; }
            = string.Empty;

        public string Duration { get; set; }
            = string.Empty;

        public string? Instructions { get; set; }

        // Audit Information
        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation Property
        public Prescription Prescription { get; set; }
            = null!;
    }
}
