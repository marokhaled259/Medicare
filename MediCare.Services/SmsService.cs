using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using MediCare.Services.NotificationFactory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MediCare.Services;

public class TwilioSettings
{
    public string AccountSid { get; set; } = string.Empty;
    public string AuthToken { get; set; } = string.Empty;
    public string FromNumber { get; set; } = string.Empty;
}

public interface ISmsService
{
    Task<DeliveryResult> SendAsync(string to, string message, CancellationToken ct = default);
}

/// <summary>SMS delivery through Twilio REST API, with optional Brevo transactional SMS support.</summary>
public class SmsService(
    HttpClient http,
    IOptions<TwilioSettings> options,
    ILogger<SmsService> logger,
    IOptions<BrevoSettings>? brevoOptions = null) : ISmsService
{
    private readonly TwilioSettings _settings = options.Value;
    private readonly BrevoSettings _brevo = brevoOptions?.Value ?? new BrevoSettings();

    public async Task<DeliveryResult> SendAsync(string to, string message, CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(_settings.AccountSid) &&
            !string.IsNullOrWhiteSpace(_settings.AuthToken) &&
            !string.IsNullOrWhiteSpace(_settings.FromNumber))
            return await SendViaTwilioAsync(to, message, ct);

        if (!string.IsNullOrWhiteSpace(_brevo.ApiKey) && !string.IsNullOrWhiteSpace(_brevo.SmsSender))
            return await SendViaBrevoAsync(to, message, ct);

        logger.LogWarning("Twilio/Brevo SMS is not configured. SMS to {To} was skipped.", to);
        return DeliveryResult.Fail("Twilio is not configured.");
    }

    private async Task<DeliveryResult> SendViaTwilioAsync(string to, string message, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"2010-04-01/Accounts/{_settings.AccountSid}/Messages.json")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["To"] = to,
                ["From"] = _settings.FromNumber,
                ["Body"] = message
            })
        };
        var credentials = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_settings.AccountSid}:{_settings.AuthToken}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);

        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode) return DeliveryResult.Ok();

            logger.LogWarning("Twilio returned HTTP {Status}", (int)response.StatusCode);
            return DeliveryResult.Fail($"Twilio error {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send SMS to {To}", to);
            return DeliveryResult.Fail(ex.Message);
        }
    }

    private async Task<DeliveryResult> SendViaBrevoAsync(string to, string message, CancellationToken ct)
    {
        var payload = new
        {
            sender = _brevo.SmsSender.Trim(),
            recipient = to.Trim(),
            content = message,
            type = "transactional"
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/transactionalSMS/send")
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Add("api-key", _brevo.ApiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode) return DeliveryResult.Ok();

            logger.LogWarning("Brevo SMS returned HTTP {Status}", (int)response.StatusCode);
            return DeliveryResult.Fail($"Brevo SMS error {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send SMS via Brevo to {To}", to);
            return DeliveryResult.Fail(ex.Message);
        }
    }
}
