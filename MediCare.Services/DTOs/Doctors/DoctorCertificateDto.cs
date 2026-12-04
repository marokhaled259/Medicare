namespace MediCare.Services.DTOs.Doctors
{
	public class DoctorCertificateDto
	{
		public int CertificateId { get; set; }
		public int DoctorId { get; set; }
		public string CertificateName { get; set; } = string.Empty;
		public string IssuingOrganization { get; set; } = string.Empty;
		public string FilePath { get; set; } = string.Empty;
		public DateOnly IssueDate { get; set; }
		public DateOnly? ExpiryDate { get; set; }
		public bool IsVerified { get; set; }
		public DateTime? VerifiedAt { get; set; }
		public DateTime UploadedAt { get; set; }
	}
}