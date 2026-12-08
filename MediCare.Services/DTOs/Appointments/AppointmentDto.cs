
using MediCare.Data.Enums;

namespace MediCare.Services.DTOs.Appointments
{
    public class AppointmentDto
    {
        public int AppointmentId { get; set; }

        // Doctor Information
        public int DoctorId { get; set; }

        public string DoctorName { get; set; }
            = string.Empty;

        public string SpecializationName { get; set; }
            = string.Empty;

        // Patient Information
        public int PatientId { get; set; }

        public string PatientName { get; set; }
            = string.Empty;

        // Appointment Information
        public DateOnly AppointmentDate { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public decimal ConsultationFee { get; set; }

        public AppointmentStatus Status { get; set; }

        public AppointmentType Type { get; set; }

        public string? Reason { get; set; }

        // Cancellation Information
        public string? CancellationReason { get; set; }

        public DateTime? CancelledAt { get; set; }

        // Audit Information
        public DateTime CreatedAt { get; set; }
    }
}
