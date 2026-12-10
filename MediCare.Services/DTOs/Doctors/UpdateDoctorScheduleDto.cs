using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Doctors
{
    public class UpdateDoctorScheduleDto
    {
        [Required]
        public int DoctorScheduleId { get; set; }

        [Required]
        public int DoctorId { get; set; }

        [Required]
        public DayOfWeek DayOfWeek { get; set; }

        [Required]
        public TimeOnly StartTime { get; set; }

        [Required]
        public TimeOnly EndTime { get; set; }

        public bool IsActive { get; set; }
    }
}