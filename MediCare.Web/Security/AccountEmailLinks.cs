using System.Net;
using MediCare.Data.Entities;
using MediCare.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace MediCare.Web.Security;

public sealed class AccountEmailLinks(UserManager<ApplicationUser> users, IEmailService email,
    IConfiguration config, ILogger<AccountEmailLinks> logger)
{
    // Never build security links from an untrusted request Host header.
    private string? Link(string action, Dictionary<string, string?> values)
    {
        if (!Uri.TryCreate(config["PublicBaseUrl"], UriKind.Absolute, out var origin) ||
            origin.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(origin.UserInfo) ||
            !string.IsNullOrEmpty(origin.Query) || !string.IsNullOrEmpty(origin.Fragment) ||
            origin.AbsolutePath != "/") return null;
        return QueryHelpers.AddQueryString(new Uri(origin, action).AbsoluteUri, values);
    }

    public async Task<bool> SendConfirmationAsync(string address, string? token = null)
    {
        try
        {
            var user = await users.FindByEmailAsync(address);
            if (user == null || user.EmailConfirmed || string.IsNullOrWhiteSpace(user.Email)) return false;
            token ??= await users.GenerateEmailConfirmationTokenAsync(user);
            return await SendAsync(
                user.Email,
                user.FullName,
                subject: "Confirm your MediCare email",
                heading: "Confirm your email address",
                intro: "Welcome to MediCare! Click the button below to verify your email address and activate email notifications for your appointments.",
                buttonLabel: "Confirm Email",
                note: "This verification link expires in 2 hours.",
                link: Link("/Account/ConfirmEmail", new() { ["userId"] = user.Id, ["token"] = token }));
        }
        catch (Exception) { logger.LogWarning("Confirmation email could not be sent."); return false; }
    }

    public async Task<bool> SendPasswordResetAsync(string address, string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return false;
        try
        {
            var user = await users.FindByEmailAsync(address);
            if (user == null || !user.IsActive || string.IsNullOrWhiteSpace(user.Email)) return false;
            return await SendAsync(
                user.Email,
                user.FullName,
                subject: "Reset your MediCare password",
                heading: "Reset your password",
                intro: "We received a request to reset the password for your MediCare account. Click the button below to choose a new password.",
                buttonLabel: "Reset Password",
                note: "For your security, this link will expire in 2 hours and can only be used once.",
                link: Link("/Account/ResetPassword", new() { ["email"] = user.Email, ["token"] = token }));
        }
        catch (Exception) { logger.LogWarning("Password reset email could not be sent."); return false; }
    }

    private async Task<bool> SendAsync(
        string address,
        string? fullName,
        string subject,
        string heading,
        string intro,
        string buttonLabel,
        string note,
        string? link)
    {
        if (link == null)
        {
            logger.LogWarning("Set PublicBaseUrl to your trusted HTTPS site origin before sending account emails.");
            return false;
        }

        var safeName = string.IsNullOrWhiteSpace(fullName) ? "there" : WebUtility.HtmlEncode(fullName.Trim());
        var safeHeading = WebUtility.HtmlEncode(heading);
        var safeIntro = WebUtility.HtmlEncode(intro);
        var safeLabel = WebUtility.HtmlEncode(buttonLabel);
        var safeNote = WebUtility.HtmlEncode(note);
        var safeLink = WebUtility.HtmlEncode(link);
        var year = DateTime.UtcNow.Year;

        var body = $$"""
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width,initial-scale=1" />
  <title>{{safeHeading}}</title>
</head>
<body style="margin:0;padding:0;background-color:#f1f5f9;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,Helvetica,Arial,sans-serif;color:#0f172a;">
  <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="background-color:#f1f5f9;padding:32px 16px;">
    <tr>
      <td align="center">
        <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="max-width:560px;background-color:#ffffff;border:1px solid #e2e8f0;border-radius:16px;overflow:hidden;">
          <tr>
            <td style="background-color:#2563eb;padding:24px 32px;text-align:left;">
              <table role="presentation" cellspacing="0" cellpadding="0" border="0">
                <tr>
                  <td style="width:36px;height:36px;background-color:#ffffff;border-radius:50%;text-align:center;vertical-align:middle;font-size:18px;font-weight:700;color:#2563eb;line-height:36px;">&#10084;</td>
                  <td style="padding-left:12px;vertical-align:middle;">
                    <div style="font-size:20px;font-weight:800;color:#ffffff;letter-spacing:-0.02em;line-height:1.1;">MediCare</div>
                    <div style="font-size:12px;color:#dbeafe;margin-top:2px;">Clinic Care Portal</div>
                  </td>
                </tr>
              </table>
            </td>
          </tr>
          <tr>
            <td style="padding:32px 32px 24px 32px;">
              <h1 style="margin:0 0 12px 0;font-size:22px;font-weight:700;color:#0f172a;line-height:1.3;">{{safeHeading}}</h1>
              <p style="margin:0 0 14px 0;font-size:15px;line-height:1.6;color:#334155;">Hi {{safeName}},</p>
              <p style="margin:0 0 24px 0;font-size:15px;line-height:1.6;color:#334155;">{{safeIntro}}</p>

              <table role="presentation" cellspacing="0" cellpadding="0" border="0" style="margin:0 0 24px 0;">
                <tr>
                  <td style="background-color:#2563eb;border-radius:10px;">
                    <a href="{{safeLink}}" target="_blank" rel="noopener" style="display:inline-block;padding:14px 28px;font-size:15px;font-weight:700;color:#ffffff;text-decoration:none;border-radius:10px;">{{safeLabel}}</a>
                  </td>
                </tr>
              </table>

              <div style="background-color:#f8fafc;border:1px solid #e2e8f0;border-radius:10px;padding:12px 16px;margin:0 0 20px 0;font-size:13px;line-height:1.5;color:#475569;">
                &#128274; {{safeNote}}
              </div>

              <p style="margin:0 0 6px 0;font-size:12.5px;color:#64748b;">If the button doesn&rsquo;t work, copy and paste this link into your browser:</p>
              <p style="margin:0 0 20px 0;font-size:12px;line-height:1.5;word-break:break-all;color:#2563eb;">
                <a href="{{safeLink}}" style="color:#2563eb;text-decoration:underline;">{{safeLink}}</a>
              </p>

              <p style="margin:0;font-size:13px;line-height:1.5;color:#64748b;">If you didn&rsquo;t request this, you can safely ignore this email&mdash;your account remains secure.</p>
            </td>
          </tr>
          <tr>
            <td style="background-color:#f8fafc;border-top:1px solid #e2e8f0;padding:16px 32px;text-align:center;font-size:12px;color:#94a3b8;">
              &copy; {{year}} MediCare Clinic &middot; Automated security message, please do not reply.
            </td>
          </tr>
        </table>
      </td>
    </tr>
  </table>
</body>
</html>
""";

        var result = await email.SendAsync(address, subject, body);
        return result.Success;
    }
}
