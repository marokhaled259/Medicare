using MediCare.Data.Context;
using MediCare.Data.Enums;
using MediCare.Services.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.BackgroundServices;
public class AppointmentReminderService(IServiceScopeFactory scopeFactory, ILogger<AppointmentReminderService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));
            do
            {
                try { await RunOnceAsync(stoppingToken); }
                catch (Exception) when (!stoppingToken.IsCancellationRequested)
                { logger.LogError("Appointment reminder cycle failed. Check database and notification configuration."); }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();
        await using var cycleLock = await SqlNotificationLock.TryAcquireAsync(db, "MediCare.ReminderCycle", ct);
        if (cycleLock == null) return;
        var utc = DateTime.UtcNow;
        var setting = await db.ClinicSettings.AsNoTracking().SingleOrDefaultAsync(s => s.ClinicSettingId == 1, ct);
        var hours = setting is { ReminderHoursBeforeAppointment: > 0 } ? setting.ReminderHoursBeforeAppointment : 24;
        var end = utc.AddHours(hours);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utc, ClinicClock.Zone));
        var last = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(end, ClinicClock.Zone));
        var candidates = await db.Appointments.AsNoTracking().Include(a => a.Doctor).Include(a => a.Patient)
            .Where(a => a.Status == AppointmentStatus.Confirmed && a.AppointmentDate >= today && a.AppointmentDate <= last)
            .ToListAsync(ct);
        foreach (var a in candidates)
        {
            ct.ThrowIfCancellationRequested();
            var starts = ClinicClock.AppointmentUtc(a.AppointmentDate, a.StartTime);
            if (!starts.HasValue || starts.Value <= utc || starts.Value > end) continue;
            var message = ClinicClock.ReminderMessage(a.AppointmentDate, a.StartTime);
            var legacy = ClinicClock.LegacyReminderMessage(a.AppointmentDate, a.StartTime);
            foreach (var userId in new[] { a.Patient.UserId, a.Doctor.UserId }.Distinct())
            {
                // Recheck the slot/status in case it was moved or cancelled while this cycle ran.
                if (!await db.Appointments.AsNoTracking().AnyAsync(x => x.AppointmentId == a.AppointmentId &&
                    x.Status == AppointmentStatus.Confirmed && x.AppointmentDate == a.AppointmentDate && x.StartTime == a.StartTime, ct)) break;
                var already = await db.Notifications.AnyAsync(n => n.AppointmentId == a.AppointmentId && n.UserId == userId &&
                    n.Type == NotificationType.AppointmentReminder && (n.Message == message || n.Message == legacy), ct);
                if (!already) await notifications.SendAsync(userId, NotificationType.AppointmentReminder, "Appointment reminder", message, a.AppointmentId);
            }
        }
        var resent = await notifications.RetryFailedAsync(ct);
        if (resent > 0) logger.LogInformation("Notification retry cycle completed: {Count} accepted.", resent);
    }
}
