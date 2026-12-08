
namespace MediCare.Services.DTOs.ClinicSettings
{
    public class ClinicSettingDto
    {
        public int ClinicSettingId { get; set; }

        // General Information
        public string ClinicName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Address { get; set; }
        public string? LogoUrl { get; set; }
        public string Currency { get; set; } = "EGP";

        // Booking Policies
        public int MaxBookingDaysInAdvance { get; set; }
        public int CancellationDeadlineHours { get; set; }
        public int RescheduleDeadlineHours { get; set; }
        public int ReminderHoursBeforeAppointment { get; set; }

        // System Settings
        public bool AllowOnlineAppointments { get; set; }
        public bool AllowPatientCancellation { get; set; }
        public bool AllowPatientRescheduling { get; set; }
        public bool MaintenanceMode { get; set; }

        // Audit Information
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public string? UpdatedBy { get; set; }
    }
}
