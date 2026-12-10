namespace MediCare.Services.DTOs.Doctors
{
    public class DoctorScheduleDto
    {
        public int DoctorScheduleId { get; set; }
        public int DoctorId { get; set; }
        public DayOfWeek DayOfWeek { get; set; }
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }
        public bool IsActive { get; set; }
    }
}