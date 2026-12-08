
using System.ComponentModel.DataAnnotations;
using MediCare.Data.Enums;

namespace MediCare.Services.DTOs.Appointments
{
    public class UpdateAppointmentStatusDto
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int AppointmentId { get; set; }

        [Required]
        [EnumDataType(typeof(AppointmentStatus))]
        public AppointmentStatus? Status { get; set; }

        [MaxLength(2000)]
        public string? Notes { get; set; }
    }
}
