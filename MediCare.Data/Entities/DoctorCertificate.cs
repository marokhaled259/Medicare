
namespace MediCare.Data.Entities
{
    public class DoctorCertificate
    {
        // Primary Key
        public int CertificateId { get; set; }

        // Foreign Keys
        public int DoctorId { get; set; }

        public string? VerifiedBy { get; set; }

        // Certificate Information
        public string CertificateName { get; set; }
            = string.Empty;

        public string IssuingOrganization { get; set; }
            = string.Empty;

        public string FilePath { get; set; }
            = string.Empty;

        public DateOnly IssueDate { get; set; }

        public DateOnly? ExpiryDate { get; set; }

        // Verification Information
        public bool IsVerified { get; set; } = false;

        public DateTime? VerifiedAt { get; set; }

        public DateTime UploadedAt { get; set; }
            = DateTime.UtcNow;

        // Navigation Properties
        public Doctor Doctor { get; set; } = null!;

        public ApplicationUser? VerifiedByUser { get; set; }
    }
}
