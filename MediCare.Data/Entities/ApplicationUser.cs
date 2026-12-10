
using Microsoft.AspNetCore.Identity;

namespace MediCare.Data.Entities
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }
        public ICollection<Notification> Notifications { get; set; }
    = new List<Notification>();
        public NotificationPreference? NotificationPreference { get; set; }


    }
}
