using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MediCare.Web.Hubs;

/// <summary>
/// Real-time channel for in-app notifications. Clients connect to /hubs/notifications
/// and listen to the "ReceiveNotification" event. SignalR maps each connection to the
/// logged-in user through ClaimTypes.NameIdentifier, so Clients.User(userId) reaches all of their devices.
/// </summary>
[Authorize]
public class NotificationHub : Hub
{
}
