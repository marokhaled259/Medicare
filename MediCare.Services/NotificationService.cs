using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services.DTOs;
using MediCare.Services.Exceptions;
using MediCare.Services.NotificationFactory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace MediCare.Services;

public interface INotificationService
{
    /// <summary>Creates the notification on every channel the user enabled. Never throws.</summary>
    Task SendAsync(string userId, NotificationType type, string title, string message, int? appointmentId = null);
    Task<List<NotificationDto>> GetMyNotificationsAsync(string userId, bool unreadOnly, int page, int pageSize);
    Task<int> GetUnreadCountAsync(string userId);
    Task MarkAsReadAsync(int notificationId, string userId);
    Task<int> MarkAllAsReadAsync(string userId);
    Task<int> RetryFailedAsync(CancellationToken ct = default);
}

public class NotificationService(
    ApplicationDbContext db,
    INotificationFactory factory,
    ILogger<NotificationService> logger) : INotificationService
{
    private const int MaxRetries = 3;

    public async Task SendAsync(string userId, NotificationType type, string title, string message, int? appointmentId = null)
    {
        try
        {
            var user = await db.Users.Include(u => u.NotificationPreference)
                .FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null || !user.IsActive) return;

            var pref = user.NotificationPreference ?? new NotificationPreference { UserId = userId };
            if (!IsTypeEnabled(pref, type)) return;

            var channels = new List<NotificationChannel>();
            if (pref.EnableInApp) channels.Add(NotificationChannel.InApp);
            if (pref.EnableEmail && !string.IsNullOrWhiteSpace(user.Email)) channels.Add(NotificationChannel.Email);
            if (pref.EnableSMS && !string.IsNullOrWhiteSpace(user.PhoneNumber)) channels.Add(NotificationChannel.SMS);
            if (channels.Count == 0) return;

            var notifications = channels.Select(c => new Notification
            {
                UserId = userId,
                AppointmentId = appointmentId,
                Title = title,
                Message = message,
                Type = type,
                Channel = c
            }).ToList();

            db.Notifications.AddRange(notifications);
            await db.SaveChangesAsync();

            foreach (var n in notifications)
                await DispatchAsync(n, user);

            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // A notification problem must never break the main operation.
            logger.LogError(ex, "Failed to send notification '{Title}' to user {UserId}", title, userId);
        }
    }

    public async Task<List<NotificationDto>> GetMyNotificationsAsync(string userId, bool unreadOnly, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Notifications.AsNoTracking()
            .Where(n => n.UserId == userId && n.Channel == NotificationChannel.InApp);
        if (unreadOnly) query = query.Where(n => !n.IsRead);

        return await query.OrderByDescending(n => n.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(n => new NotificationDto(n.NotificationId, n.Title, n.Message, n.Type,
                n.IsRead, n.ReadAt, n.AppointmentId, n.CreatedAt))
            .ToListAsync();
    }

    public Task<int> GetUnreadCountAsync(string userId) =>
        db.Notifications.CountAsync(n => n.UserId == userId && n.Channel == NotificationChannel.InApp && !n.IsRead);

    public async Task MarkAsReadAsync(int notificationId, string userId)
    {
        var n = await db.Notifications.FirstOrDefaultAsync(x => x.NotificationId == notificationId && x.UserId == userId)
            ?? throw new NotFoundException("Notification not found.");
        if (n.IsRead) return;

        n.IsRead = true;
        n.ReadAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    public async Task<int> MarkAllAsReadAsync(string userId)
    {
        var unread = await db.Notifications
            .Where(n => n.UserId == userId && n.Channel == NotificationChannel.InApp && !n.IsRead)
            .ToListAsync();
        foreach (var n in unread)
        {
            n.IsRead = true;
            n.ReadAt = DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
        return unread.Count;
    }

    public async Task<int> RetryFailedAsync(CancellationToken ct = default)
    {
        var failed = await db.Notifications.Include(n => n.User)
            .Where(n => n.Status == NotificationStatus.Failed && n.RetryCount < MaxRetries)
            .OrderBy(n => n.CreatedAt).Take(50)
            .ToListAsync(ct);

        foreach (var n in failed)
            await DispatchAsync(n, n.User, ct);

        await db.SaveChangesAsync(ct);
        return failed.Count(n => n.Status == NotificationStatus.Sent);
    }

    // ---- helpers ----

    private async Task DispatchAsync(Notification n, ApplicationUser user, CancellationToken ct = default)
    {
        try
        {
            var result = await factory.Create(n.Channel).SendAsync(n, user, ct);
            if (result.Success)
            {
                n.Status = NotificationStatus.Sent;
                n.SentAt = DateTime.UtcNow;
                n.ErrorMessage = null;
            }
            else
            {
                MarkFailed(n, result.Error);
            }
        }
        catch (Exception ex)
        {
            MarkFailed(n, ex.Message);
        }
    }

    private static void MarkFailed(Notification n, string? error)
    {
        n.Status = NotificationStatus.Failed;
        n.RetryCount++;
        n.ErrorMessage = error;
    }

    private static bool IsTypeEnabled(NotificationPreference p, NotificationType type) => type switch
    {
        NotificationType.AppointmentReminder => p.EnableAppointmentReminders,
        NotificationType.AppointmentBooked or NotificationType.AppointmentConfirmed or
        NotificationType.AppointmentRejected or NotificationType.AppointmentCancelled or
        NotificationType.AppointmentRescheduled => p.EnableAppointmentUpdates,
        NotificationType.PrescriptionIssued or NotificationType.MedicalDocumentUploaded => p.EnableMedicalUpdates,
        _ => p.EnableGeneralNotifications
    };
}
