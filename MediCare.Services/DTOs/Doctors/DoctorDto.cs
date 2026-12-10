using MediCare.Data.Enums;

namespace MediCare.Services.DTOs.Doctors
{
    public class DoctorDto
    {
        public int DoctorId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }

        public int SpecializationId { get; set; }
        public string SpecializationName { get; set; } = string.Empty;

        public string? Bio { get; set; }
        public decimal ConsultationFee { get; set; }
        public string? ProfileImageUrl { get; set; }
        public string LicenseNumber { get; set; } = string.Empty;
        public int YearsOfExperience { get; set; }
        public string ClinicAddress { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public int AppointmentDuration { get; set; }

        public DoctorApprovalStatus ApprovalStatus { get; set; }
        public bool IsActive { get; set; }
        public bool IsAvailable { get; set; } = true;
        public List<DoctorCertificateDto> Certificates { get; set; } = new();
    }
}