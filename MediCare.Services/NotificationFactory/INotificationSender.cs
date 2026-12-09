using MediCare.Data.Entities;
using MediCare.Data.Enums;

namespace MediCare.Services.NotificationFactory;

public record DeliveryResult(bool Success, string? Error = null)
{
    public static DeliveryResult Ok() => new(true);
    public static DeliveryResult Fail(string error) => new(false, error);
}

/// <summary>One implementation per delivery channel (Factory pattern).</summary>
public interface INotificationSender
{
    NotificationChannel Channel { get; }
    Task<DeliveryResult> SendAsync(Notification notification, ApplicationUser user, CancellationToken ct = default);
}

/// <summary>Implemented in MediCare.Web with SignalR, so Services doesn't depend on the Web project.</summary>
public interface IRealtimeNotifier
{
    Task PushAsync(string userId, object payload, CancellationToken ct = default);
}
