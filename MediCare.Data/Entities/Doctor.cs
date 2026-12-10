
using MediCare.Data.Enums;

namespace MediCare.Data.Entities
{
    public class Doctor
    {
        // Primary Key
        public int DoctorId { get; set; }

        // Foreign Keys
        public string UserId { get; set; } = string.Empty;

        public int SpecializationId { get; set; }

        // Doctor Information
        public string? Bio { get; set; }

        public decimal ConsultationFee { get; set; }

        public string? ProfileImageUrl { get; set; }

        public string LicenseNumber { get; set; } = string.Empty;

        public int YearsOfExperience { get; set; }

        public string ClinicAddress { get; set; } = string.Empty;

        public string City { get; set; } = string.Empty;

        public int AppointmentDuration { get; set; } = 30;

        // Account Approval
        public DoctorApprovalStatus ApprovalStatus { get; set; }
            = DoctorApprovalStatus.Pending;

        public RegistrationSource RegistrationSource { get; set; }
            = RegistrationSource.SelfRegistration;

        public bool IsActive { get; set; } = false;
        public bool IsAvailable { get; set; } = true;

        public string? ApprovedBy { get; set; }

        public DateTime? ApprovedAt { get; set; }

        public string? RejectionReason { get; set; }

        // Audit Information
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }


        // Navigation Properties
        public ApplicationUser User { get; set; } = null!;

        public Specialization Specialization { get; set; } = null!;

        public ApplicationUser? ApprovedByUser { get; set; }

        public ICollection<DoctorCertificate> Certificates { get; set; }
            = new List<DoctorCertificate>();

        public ICollection<DoctorSchedule> Schedules { get; set; }
            = new List<DoctorSchedule>();

        public ICollection<DoctorVacation> Vacations { get; set; }
            = new List<DoctorVacation>();

        public ICollection<Appointment> Appointments { get; set; }
            = new List<Appointment>();

        public ICollection<Prescription> Prescriptions { get; set; }
            = new List<Prescription>();
    }
        }
 