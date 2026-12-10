
using MediCare.Data.Enums;

namespace MediCare.Data.Entities
{
    public class Notification
    {
        // Primary Key
        public int NotificationId { get; set; }

        // Foreign Keys
        public string UserId { get; set; }
            = string.Empty;

        public int? AppointmentId { get; set; }

        // Notification Information
        public string Title { get; set; }
            = string.Empty;

        public string Message { get; set; }
            = string.Empty;

        public NotificationType Type { get; set; }

        public NotificationChannel Channel { get; set; }
            = NotificationChannel.InApp;

        public NotificationStatus Status { get; set; }
            = NotificationStatus.Pending;

        // Read Information
        public bool IsRead { get; set; } = false;

        public DateTime? ReadAt { get; set; }

        // Delivery Information
        public DateTime? ScheduledAt { get; set; }

        public DateTime? SentAt { get; set; }

        public int RetryCount { get; set; } = 0;

        public string? ErrorMessage { get; set; }

        // Audit Information
        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        // Navigation Properties
        public ApplicationUser User { get; set; } = null!;

        public Appointment? Appointment { get; set; }
    }
}
