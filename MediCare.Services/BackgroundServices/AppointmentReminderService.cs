using MediCare.Data.Context;
using MediCare.Data.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MediCare.Services.BackgroundServices;

/// <summary>
/// Every 15 minutes: (1) reminds doctor and patient about confirmed appointments that start within
/// ClinicSetting.ReminderHoursBeforeAppointment hours (24 if no setting exists),
/// (2) retries notifications that failed to send.
/// </summary>
public class AppointmentReminderService(IServiceScopeFactory scopeFactory, ILogger<AppointmentReminderService> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Small delay so the app (and database) finish starting first.
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Appointment reminder cycle failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);

        var setting = await db.ClinicSettings.AsNoTracking().FirstOrDefaultAsync(ct);
        var hours = setting is { ReminderHoursBeforeAppointment: > 0 } ? setting.ReminderHoursBeforeAppointment : 24;
        var windowEnd = now.AddHours(hours);
        var lastDate = DateOnly.FromDateTime(windowEnd);

        // Candidate appointments (today until the end of the window), filtered precisely in memory.
        var candidates = await db.Appointments.AsNoTracking()
            .Include(a => a.Doctor).Include(a => a.Patient)
            .Where(a => a.Status == AppointmentStatus.Confirmed &&
                        a.AppointmentDate >= today && a.AppointmentDate <= lastDate)
            .ToListAsync(ct);

        var due = candidates
            .Where(a =>
            {
                var start = a.AppointmentDate.ToDateTime(a.StartTime);
                return start > now && start <= windowEnd;
            })
            .ToList();


        foreach (var a in due)
        {
            var when = $"{a.AppointmentDate:yyyy-MM-dd} at {a.StartTime:HH:mm}";

            var recipients = new[]
            {
        a.Patient.UserId,
        a.Doctor.UserId
    }.Distinct();

            foreach (var userId in recipients)
            {
                var already = await db.Notifications.AnyAsync(n =>
                    n.AppointmentId == a.AppointmentId &&
                    n.UserId == userId &&
                    n.Type == NotificationType.AppointmentReminder, ct);

                if (already) continue;

                await notifications.SendAsync(
                    userId,
                    NotificationType.AppointmentReminder,
                    "Appointment reminder",
                    $"You have an appointment on {when}.",
                    a.AppointmentId);
            }
        }


        var resent = await notifications.RetryFailedAsync(ct);
        if (due.Count > 0 || resent > 0)
            logger.LogInformation("Reminder cycle: {Reminders} appointment(s) reminded, {Resent} notification(s) re-sent.",
                due.Count, resent);
    }
}
