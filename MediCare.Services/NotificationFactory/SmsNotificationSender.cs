using MediCare.Data.Entities;
using MediCare.Data.Enums;

namespace MediCare.Services.NotificationFactory;

public class SmsNotificationSender(ISmsService sms) : INotificationSender
{
    public NotificationChannel Channel => NotificationChannel.SMS;

    public Task<DeliveryResult> SendAsync(Notification n, ApplicationUser user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(user.PhoneNumber))
            return Task.FromResult(DeliveryResult.Fail("User has no phone number."));

        return sms.SendAsync(user.PhoneNumber, $"{n.Title}: {n.Message}", ct);
    }
}
