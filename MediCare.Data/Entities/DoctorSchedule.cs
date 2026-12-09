
namespace MediCare.Data.Entities
{
    public class DoctorSchedule
    {
        // Primary Key
        public int DoctorScheduleId { get; set; }

        // Foreign Key
        public int DoctorId { get; set; }

        // Working Hours
        public DayOfWeek DayOfWeek { get; set; }

        public TimeOnly StartTime { get; set; }

        public TimeOnly EndTime { get; set; }

        public bool IsActive { get; set; } = true;

        // Audit Information
        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation Property
        public Doctor Doctor { get; set; } = null!;
    }
}
