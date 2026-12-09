using System.Net;
using MediCare.Data.Entities;
using MediCare.Data.Enums;

namespace MediCare.Services.NotificationFactory;

public class EmailNotificationSender(IEmailService email) : INotificationSender
{
    public NotificationChannel Channel => NotificationChannel.Email;

    public Task<DeliveryResult> SendAsync(Notification n, ApplicationUser user, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(user.Email))
            return Task.FromResult(DeliveryResult.Fail("User has no email address."));

        var body = $"<h3>{WebUtility.HtmlEncode(n.Title)}</h3><p>{WebUtility.HtmlEncode(n.Message)}</p><hr/><small>MediCare</small>";
        return email.SendAsync(user.Email, n.Title, body, ct);
    }
}
