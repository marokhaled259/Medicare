using MediCare.Services.NotificationFactory;
using Microsoft.AspNetCore.SignalR;

namespace MediCare.Web.Hubs;

public class SignalRNotifier(IHubContext<NotificationHub> hub) : IRealtimeNotifier
{
    public Task PushAsync(string userId, object payload, CancellationToken ct = default) =>
        hub.Clients.User(userId).SendAsync("ReceiveNotification", payload, ct);
}
