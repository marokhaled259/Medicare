using MediCare.Data.Enums;

namespace MediCare.Services.DTOs;

public record NotificationDto(
    int NotificationId, string Title, string Message, NotificationType Type,
    bool IsRead, DateTime? ReadAt, int? AppointmentId, DateTime CreatedAt);

public class NotificationPreferenceDto
{
    public bool EnableInApp { get; set; } = true;
    public bool EnableEmail { get; set; } = true;
    public bool EnableSMS { get; set; }
    public bool EnableAppointmentReminders { get; set; } = true;
    public bool EnableAppointmentUpdates { get; set; } = true;
    public bool EnableMedicalUpdates { get; set; } = true;
    public bool EnableGeneralNotifications { get; set; } = true;
}
