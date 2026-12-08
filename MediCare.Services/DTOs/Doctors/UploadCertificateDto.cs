using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace MediCare.Services.DTOs.Doctors
{
    public class UploadCertificateDto
    {
        [Required]
        public int DoctorId { get; set; }

        [Required(ErrorMessage = "Certificate name is required.")]
        [StringLength(150)]
        public string CertificateName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Issuing organization is required.")]
        [StringLength(150)]
        public string IssuingOrganization { get; set; } = string.Empty;

        [Required(ErrorMessage = "Issue date is required.")]
        public DateOnly IssueDate { get; set; }

        public DateOnly? ExpiryDate { get; set; }

        [Required(ErrorMessage = "Certificate file is required.")]
        public IFormFile CertificateFile { get; set; } = null!;
    }
}