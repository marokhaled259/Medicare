using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services.DTOs;

namespace MediCare.Services.NotificationFactory;

public class InAppNotificationSender(IRealtimeNotifier notifier) : INotificationSender
{
    public NotificationChannel Channel => NotificationChannel.InApp;

    public async Task<DeliveryResult> SendAsync(Notification n, ApplicationUser user, CancellationToken ct = default)
    {
        // The notification is already stored in the DB; here we only push it live (SignalR).
        // If the user is offline they will see it the next time they load their notifications.
        var dto = new NotificationDto(n.NotificationId, n.Title, n.Message, n.Type,
            n.IsRead, n.ReadAt, n.AppointmentId, n.CreatedAt);
        await notifier.PushAsync(user.Id, dto, ct);
        return DeliveryResult.Ok();
    }
}
