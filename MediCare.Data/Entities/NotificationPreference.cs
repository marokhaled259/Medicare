
namespace MediCare.Data.Entities
{
    public class NotificationPreference
    {
        // Primary Key
        public int NotificationPreferenceId { get; set; }

        // Foreign Key
        public string UserId { get; set; }
            = string.Empty;

        // Notification Channels
        public bool EnableInApp { get; set; } = true;

        public bool EnableEmail { get; set; } = true;

        public bool EnableSMS { get; set; } = false;

        // Notification Preferences
        public bool EnableAppointmentReminders { get; set; }
            = true;

        public bool EnableAppointmentUpdates { get; set; }
            = true;

        public bool EnableMedicalUpdates { get; set; }
            = true;

        public bool EnableGeneralNotifications { get; set; }
            = true;

        // Audit Information
        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation Property
        public ApplicationUser User { get; set; } = null!;
    }
}
