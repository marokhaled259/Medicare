
using System.ComponentModel.DataAnnotations;
using MediCare.Data.Enums;

namespace MediCare.Services.DTOs.Appointments
{
    public class CreateAppointmentDto
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int DoctorId { get; set; }

        [Required]
        public DateOnly? AppointmentDate { get; set; }

        [Required]
        public TimeOnly? StartTime { get; set; }

        [Required]
        [EnumDataType(typeof(AppointmentType))]
        public AppointmentType Type { get; set; }
            = AppointmentType.InPerson;

        [MaxLength(1000)]
        public string? Reason { get; set; }
    }
}
