
namespace MediCare.Data.Entities
{
    public class Patient
    {
        // Primary Key
        public int PatientId { get; set; }

        // Foreign Key
        public string UserId { get; set; } = string.Empty;

        // Personal Information
        public DateOnly DateOfBirth { get; set; }

        public string Gender { get; set; } = string.Empty;

        public string? Address { get; set; }

        public string? City { get; set; }

        public string? ProfileImageUrl { get; set; }

        // Medical Information
        public string? BloodType { get; set; }

        public string? Allergies { get; set; }

        public string? ChronicDiseases { get; set; }

        public string? MedicalHistory { get; set; }

        // Emergency Contact
        public string? EmergencyContactName { get; set; }

        public string? EmergencyContactPhone { get; set; }

        // Audit Information
        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation Property
        public ApplicationUser User { get; set; } = null!;
        public ICollection<Appointment> Appointments { get; set; }
    = new List<Appointment>();
    }
}
