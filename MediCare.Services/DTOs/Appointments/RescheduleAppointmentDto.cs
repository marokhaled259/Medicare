
using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Appointments
{
    public class RescheduleAppointmentDto
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int AppointmentId { get; set; }

        [Required]
        public DateOnly? NewAppointmentDate { get; set; }

        [Required]
        public TimeOnly? NewStartTime { get; set; }
    }
}
