
using MediCare.Data.Enums;

namespace MediCare.Data.Entities
{
    public class MedicalDocument
    {
        // Primary Key
        public int MedicalDocumentId { get; set; }

        // Foreign Keys
        public int MedicalRecordId { get; set; }

        public string UploadedBy { get; set; }
            = string.Empty;

        // Document Information
        public string Title { get; set; }
            = string.Empty;

        public string? Description { get; set; }

        public MedicalDocumentType DocumentType { get; set; }

        // File Information
        public string FileName { get; set; }
            = string.Empty;

        public string FilePath { get; set; }
            = string.Empty;

        public string ContentType { get; set; }
            = string.Empty;

        public long FileSize { get; set; }

        // Audit Information
        public DateTime UploadedAt { get; set; }
            = DateTime.UtcNow;

        // Navigation Properties
        public MedicalRecord MedicalRecord { get; set; }
            = null!;

        public ApplicationUser UploadedByUser { get; set; }
            = null!;
    }
}
