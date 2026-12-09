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

public interface IEmailService
{
    Task<DeliveryResult> SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default);
}

/// <summary>SendGrid integration through its REST API (no extra NuGet package needed).</summary>
public class EmailService(HttpClient http, IOptions<SendGridSettings> options, ILogger<EmailService> logger) : IEmailService
{
    private readonly SendGridSettings _settings = options.Value;

    public async Task<DeliveryResult> SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.ApiKey) || string.IsNullOrWhiteSpace(_settings.FromEmail))
        {
            logger.LogWarning("SendGrid is not configured. Email to {To} was skipped.", to);
            return DeliveryResult.Fail("SendGrid is not configured.");
        }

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

            var error = await response.Content.ReadAsStringAsync(ct);
            logger.LogWarning("SendGrid returned {Status}: {Error}", (int)response.StatusCode, error);
            return DeliveryResult.Fail($"SendGrid error {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send email to {To}", to);
            return DeliveryResult.Fail(ex.Message);
        }
    }
}
