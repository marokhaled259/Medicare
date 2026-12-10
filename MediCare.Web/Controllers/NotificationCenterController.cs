using System.Security.Claims;
using MediCare.Services;
using MediCare.Services.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

[Authorize]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class NotificationCenterController(INotificationService notifications, INotificationPreferenceService preferences) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, bool unreadOnly = false)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id == null) return Unauthorized();
        if (page < 1 || page > 100000) return BadRequest();
        ViewBag.Page = page;
        ViewBag.UnreadOnly = unreadOnly;
        ViewBag.UnreadCount = await notifications.GetUnreadCountAsync(id);
        return View(await notifications.GetMyNotificationsAsync(id, unreadOnly, page, 20));
    }

    [HttpPost]
    public async Task<IActionResult> Read(int notificationId)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id == null) return Unauthorized();
        await notifications.MarkAsReadAsync(notificationId, id);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ReadAll()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id == null) return Unauthorized();
        await notifications.MarkAllAsReadAsync(id);
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Preferences()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id == null) return Unauthorized();
        return View(await preferences.GetAsync(id));
    }

    [HttpPost]
    public async Task<IActionResult> Preferences(NotificationPreferenceDto dto)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (id == null) return Unauthorized();
        if (!ModelState.IsValid) return View(dto);
        await preferences.UpdateAsync(id, dto);
        TempData["Success"] = "Notification preferences saved.";
        return RedirectToAction(nameof(Preferences));
    }
}