namespace MediCare.Services.DTOs.Patients
{
	public class PatientDto
	{
		public int PatientId { get; set; }
		public string UserId { get; set; } = string.Empty;
		public string FullName { get; set; } = string.Empty;
		public string Email { get; set; } = string.Empty;
		public string? PhoneNumber { get; set; }

		public DateOnly DateOfBirth { get; set; }
		public string Gender { get; set; } = string.Empty;
		public string? Address { get; set; }
		public string? City { get; set; }
		public string? ProfileImageUrl { get; set; }

		public string? BloodType { get; set; }
		public string? Allergies { get; set; }
		public string? ChronicDiseases { get; set; }
		public string? MedicalHistory { get; set; }

		public string? EmergencyContactName { get; set; }
		public string? EmergencyContactPhone { get; set; }
	}
}