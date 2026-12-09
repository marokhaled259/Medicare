using MediCare.Services;
using MediCare.Services.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[ApiController]
[Authorize]
[Route("api/notifications")]
public class NotificationController(
    INotificationService notifications,
    INotificationPreferenceService preferences) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetMine([FromQuery] bool unreadOnly = false, [FromQuery] int page = 1, [FromQuery] int pageSize = 20) =>
        Ok(await notifications.GetMyNotificationsAsync(User.GetUserId(), unreadOnly, page, pageSize));

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount() =>
        Ok(new { count = await notifications.GetUnreadCountAsync(User.GetUserId()) });

    [HttpPut("{id:int}/read")]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        await notifications.MarkAsReadAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpPut("read-all")]
    public async Task<IActionResult> MarkAllAsRead() =>
        Ok(new { marked = await notifications.MarkAllAsReadAsync(User.GetUserId()) });

    [HttpPost("retry-failed")]
    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> RetryFailed() =>
        Ok(new { resent = await notifications.RetryFailedAsync() });

    // ---- Preferences ----

    [HttpGet("preferences")]
    public async Task<IActionResult> GetPreferences() =>
        Ok(await preferences.GetAsync(User.GetUserId()));

    [HttpPut("preferences")]
    public async Task<IActionResult> UpdatePreferences(NotificationPreferenceDto dto) =>
        Ok(await preferences.UpdateAsync(User.GetUserId(), dto));
}

