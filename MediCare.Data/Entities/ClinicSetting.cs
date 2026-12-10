
namespace MediCare.Data.Entities
{
    public class ClinicSetting
    {
        // Primary Key
        public int ClinicSettingId { get; set; }

        // Clinic Information
        public string ClinicName { get; set; }
            = "MediCare";

        public string? Email { get; set; }

        public string? PhoneNumber { get; set; }

        public string? Address { get; set; }

        public string? LogoUrl { get; set; }

        public string Currency { get; set; } = "EGP";

        // Appointment Settings
        public int MaxBookingDaysInAdvance { get; set; }
            = 30;

        public int CancellationDeadlineHours { get; set; }
            = 24;

        public int RescheduleDeadlineHours { get; set; }
            = 24;

        public int ReminderHoursBeforeAppointment { get; set; }
            = 24;

        public bool AllowOnlineAppointments { get; set; }
            = false;

        public bool AllowPatientCancellation { get; set; }
            = true;

        public bool AllowPatientRescheduling { get; set; }
            = true;

        // System Settings
        public bool MaintenanceMode { get; set; }
            = false;

        // Audit Information
        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        public string? UpdatedBy { get; set; }

        // Navigation Property
        public ApplicationUser? UpdatedByUser { get; set; }
    }
}
