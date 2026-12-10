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

        var safeName = string.IsNullOrWhiteSpace(user.FullName) ? "there" : WebUtility.HtmlEncode(user.FullName.Trim());
        var safeTitle = WebUtility.HtmlEncode(n.Title);
        var safeMessage = WebUtility.HtmlEncode(n.Message);
        var year = DateTime.UtcNow.Year;

        var body = $$"""
<!doctype html>
<html lang="en">
<head><meta charset="utf-8" /><meta name="viewport" content="width=device-width,initial-scale=1" /></head>
<body style="margin:0;padding:0;background-color:#f1f5f9;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Helvetica,Arial,sans-serif;color:#0f172a;">
  <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="background-color:#f1f5f9;padding:32px 16px;">
    <tr>
      <td align="center">
        <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="max-width:560px;background-color:#ffffff;border:1px solid #e2e8f0;border-radius:16px;overflow:hidden;">
          <tr>
            <td style="background-color:#2563eb;padding:20px 28px;">
              <span style="font-size:19px;font-weight:800;color:#ffffff;letter-spacing:-0.02em;">&#10084; MediCare</span>
            </td>
          </tr>
          <tr>
            <td style="padding:28px;">
              <h2 style="margin:0 0 10px 0;font-size:20px;font-weight:700;color:#0f172a;">{{safeTitle}}</h2>
              <p style="margin:0 0 12px 0;font-size:14.5px;color:#334155;">Hi {{safeName}},</p>
              <div style="background-color:#f8fafc;border:1px solid #e2e8f0;border-radius:12px;padding:14px 16px;font-size:14.5px;line-height:1.6;color:#1e293b;">{{safeMessage}}</div>
            </td>
          </tr>
          <tr>
            <td style="background-color:#f8fafc;border-top:1px solid #e2e8f0;padding:14px 28px;text-align:center;font-size:12px;color:#94a3b8;">
              &copy; {{year}} MediCare Clinic &middot; Manage email alerts in Notification Preferences.
            </td>
          </tr>
        </table>
      </td>
    </tr>
  </table>
</body>
</html>
""";

        return email.SendAsync(user.Email, n.Title, body, ct);
    }
}
