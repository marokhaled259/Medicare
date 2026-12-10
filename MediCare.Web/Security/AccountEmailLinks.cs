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
    private string? Link(string action, Dictionary<string,string?> values)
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
            return await SendAsync(user.Email, "Confirm your MediCare email", "Confirm email",
                Link("/Account/ConfirmEmail", new() { ["userId"] = user.Id, ["token"] = token }));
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
            return await SendAsync(user.Email, "Set or reset your MediCare password", "Set password",
                Link("/Account/ResetPassword", new() { ["email"] = user.Email, ["token"] = token }));
        }
        catch (Exception) { logger.LogWarning("Password reset email could not be sent."); return false; }
    }

    private async Task<bool> SendAsync(string address, string subject, string label, string? link)
    {
        if (link == null)
        {
            logger.LogWarning("Set PublicBaseUrl to your trusted HTTPS site origin before sending account emails.");
            return false;
        }
        var body = $"<p>You requested an account action at MediCare.</p><p><a href=\"{WebUtility.HtmlEncode(link)}\">{WebUtility.HtmlEncode(label)}</a></p><p>If you did not request this, ignore this email.</p>";
        var result = await email.SendAsync(address, subject, body);
        return result.Success;
    }
}
