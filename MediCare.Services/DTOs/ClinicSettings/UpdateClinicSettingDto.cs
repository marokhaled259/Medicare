
using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.ClinicSettings
{
    public class UpdateClinicSettingDto
    {
        // General Information

        [Required]
        [StringLength(100)]
        public string ClinicName { get; set; } = string.Empty;

        [EmailAddress]
        [StringLength(100)]
        public string? Email { get; set; }

        [Phone]
        [StringLength(20)]
        public string? PhoneNumber { get; set; }

        [StringLength(250)]
        public string? Address { get; set; }

        [StringLength(250)]
        public string? LogoUrl { get; set; }

        [Required]
        [RegularExpression(@"^[A-Z]{3}$")]
        public string Currency { get; set; } = "EGP";

        // Booking Policies

        [Required]
        [Range(1, 365)]
        public int? MaxBookingDaysInAdvance { get; set; }

        [Required]
        [Range(0, 720)]
        public int? CancellationDeadlineHours { get; set; }

        [Required]
        [Range(0, 720)]
        public int? RescheduleDeadlineHours { get; set; }

        [Required]
        [Range(1, 720)]
        public int? ReminderHoursBeforeAppointment { get; set; }

        // System Settings

        [Required]
        public bool? AllowOnlineAppointments { get; set; }

        [Required]
        public bool? AllowPatientCancellation { get; set; }

        [Required]
        public bool? AllowPatientRescheduling { get; set; }

        [Required]
        public bool? MaintenanceMode { get; set; }
    }
}
