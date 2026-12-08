
using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Appointments
{
    public class CancelAppointmentDto
    {
        [Required]
        [Range(1, int.MaxValue)]
        public int AppointmentId { get; set; }

        [Required]
        [MaxLength(500)]
        public string CancellationReason { get; set; }
            = string.Empty;
    }
}
