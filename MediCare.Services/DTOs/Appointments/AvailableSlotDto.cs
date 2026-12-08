
namespace MediCare.Services.DTOs.Appointments
{
    public class AvailableSlotDto
    {
        public int DoctorId { get; set; }

        public DateOnly AppointmentDate { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public bool IsAvailable { get; set; }
    }
}
