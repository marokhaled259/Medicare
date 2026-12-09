
using MediCare.Data.Enums;

namespace MediCare.Data.Entities
{
    public class Appointment
    {
        // Primary Key
        public int AppointmentId { get; set; }

        // Foreign Keys
        public int DoctorId { get; set; }

        public int PatientId { get; set; }

        // Appointment Information
        public DateOnly AppointmentDate { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public decimal ConsultationFee { get; set; }

        public AppointmentStatus Status { get; set; }
            = AppointmentStatus.Pending;

        public AppointmentType Type { get; set; }
            = AppointmentType.InPerson;

        public string? Reason { get; set; }

        public string? Notes { get; set; }

        // Cancellation Information
        public string? CancellationReason { get; set; }

        public DateTime? CancelledAt { get; set; }

        // Audit Information
        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation Properties
        public Doctor Doctor { get; set; } = null!;
        public Patient Patient { get; set; } = null!;
        public MedicalRecord? MedicalRecord { get; set; }
        public ICollection<Notification> Notifications { get; set; }
    = new List<Notification>();
    }
}
