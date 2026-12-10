using System.Net.Http.Headers;
using System.Net.Http.Json;
using MediCare.Services.NotificationFactory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MediCare.Services;

public class SendGridSettings
{
    public string ApiKey { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = "MediCare";
}

public class BrevoSettings
{
    public string ApiKey { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = "MediCare";
    public string SmsSender { get; set; } = "MediCare";
}

public interface IEmailService
{
    Task<DeliveryResult> SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default);
}

/// <summary>Email delivery through SendGrid REST API, with optional Brevo transactional email support.</summary>
public class EmailService(
    HttpClient http,
    IOptions<SendGridSettings> options,
    ILogger<EmailService> logger,
    IOptions<BrevoSettings>? brevoOptions = null) : IEmailService
{
    private readonly SendGridSettings _settings = options.Value;
    private readonly BrevoSettings _brevo = brevoOptions?.Value ?? new BrevoSettings();

    public async Task<DeliveryResult> SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(_settings.ApiKey) && !string.IsNullOrWhiteSpace(_settings.FromEmail))
            return await SendViaSendGridAsync(to, subject, htmlBody, ct);

        if (!string.IsNullOrWhiteSpace(_brevo.ApiKey) && !string.IsNullOrWhiteSpace(_brevo.FromEmail))
            return await SendViaBrevoAsync(to, subject, htmlBody, ct);

        logger.LogWarning("SendGrid/Brevo is not configured. Email to {To} was skipped.", to);
        return DeliveryResult.Fail("SendGrid is not configured.");
    }

    private async Task<DeliveryResult> SendViaSendGridAsync(string to, string subject, string htmlBody, CancellationToken ct)
    {
        var payload = new
        {
            personalizations = new[] { new { to = new[] { new { email = to } } } },
            from = new { email = _settings.FromEmail, name = _settings.FromName },
            subject,
            content = new[] { new { type = "text/html", value = htmlBody } }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "v3/mail/send")
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _settings.ApiKey);

        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode) return DeliveryResult.Ok();

            logger.LogWarning("SendGrid returned HTTP {Status}", (int)response.StatusCode);
            return DeliveryResult.Fail($"SendGrid error {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send email to {To}", to);
            return DeliveryResult.Fail(ex.Message);
        }
    }

    private async Task<DeliveryResult> SendViaBrevoAsync(string to, string subject, string htmlBody, CancellationToken ct)
    {
        var payload = new
        {
            sender = new { email = _brevo.FromEmail, name = string.IsNullOrWhiteSpace(_brevo.FromName) ? "MediCare" : _brevo.FromName },
            to = new[] { new { email = to } },
            subject,
            htmlContent = htmlBody
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email")
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Add("api-key", _brevo.ApiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode) return DeliveryResult.Ok();

            logger.LogWarning("Brevo email returned HTTP {Status}", (int)response.StatusCode);
            return DeliveryResult.Fail($"Brevo error {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send email via Brevo to {To}", to);
            return DeliveryResult.Fail(ex.Message);
        }
    }
}
