using System.Net.Http.Headers;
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

/// <summary>Twilio integration through its REST API (no extra NuGet package needed).</summary>
public class SmsService(HttpClient http, IOptions<TwilioSettings> options, ILogger<SmsService> logger) : ISmsService
{
    private readonly TwilioSettings _settings = options.Value;

    public async Task<DeliveryResult> SendAsync(string to, string message, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.AccountSid) ||
            string.IsNullOrWhiteSpace(_settings.AuthToken) ||
            string.IsNullOrWhiteSpace(_settings.FromNumber))
        {
            logger.LogWarning("Twilio is not configured. SMS to {To} was skipped.", to);
            return DeliveryResult.Fail("Twilio is not configured.");
        }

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

            var error = await response.Content.ReadAsStringAsync(ct);
            logger.LogWarning("Twilio returned {Status}: {Error}", (int)response.StatusCode, error);
            return DeliveryResult.Fail($"Twilio error {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send SMS to {To}", to);
            return DeliveryResult.Fail(ex.Message);
        }
    }
}
