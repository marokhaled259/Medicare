using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services;
using MediCare.Services.NotificationFactory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace MediCare.Tests;

public class NotificationServiceTests
{
    private class FakeSender(NotificationChannel channel, Func<bool> succeeds) : INotificationSender
    {
        public NotificationChannel Channel => channel;
        public Task<DeliveryResult> SendAsync(Notification n, ApplicationUser user, CancellationToken ct = default) =>
            Task.FromResult(succeeds() ? DeliveryResult.Ok() : DeliveryResult.Fail("boom"));
    }

    private static NotificationService Create(MediCare.Data.Context.ApplicationDbContext db, Func<bool> emailSucceeds) =>
        new(db,
            new NotificationFactory(new INotificationSender[]
            {
                new FakeSender(NotificationChannel.InApp, () => true),
                new FakeSender(NotificationChannel.Email, emailSucceeds),
                new FakeSender(NotificationChannel.SMS, () => true)
            }),
            NullLogger<NotificationService>.Instance);

    private static async Task AddUserAsync(MediCare.Data.Context.ApplicationDbContext db, NotificationPreference pref)
    {
        pref.UserId = "u1";
        db.Users.Add(new ApplicationUser { EmailConfirmed = true, PhoneNumberConfirmed = true, Id = "u1", UserName = "u1@test", Email = "u1@test", FullName = "U One", NotificationPreference = pref });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Creates_one_row_per_enabled_channel()
    {
        using var db = TestData.NewDb();
        await AddUserAsync(db, new NotificationPreference { EnableEmail = true, EnableSMS = false });

        await Create(db, () => true).SendAsync("u1", NotificationType.General, "Hi", "Hello");

        var rows = await db.Notifications.ToListAsync();
        Assert.Equal(2, rows.Count); // InApp + Email
        Assert.All(rows, r => Assert.Equal(NotificationStatus.Sent, r.Status));
    }

    [Fact]
    public async Task Respects_disabled_notification_category()
    {
        using var db = TestData.NewDb();
        await AddUserAsync(db, new NotificationPreference { EnableMedicalUpdates = false });

        await Create(db, () => true).SendAsync("u1", NotificationType.PrescriptionIssued, "Rx", "New prescription");

        Assert.Empty(await db.Notifications.ToListAsync());
    }

    [Fact]
    public async Task Failed_delivery_is_marked_failed_then_retried()
    {
        using var db = TestData.NewDb();
        await AddUserAsync(db, new NotificationPreference { EnableInApp = false, EnableEmail = true });
        var emailWorks = false;
        var service = Create(db, () => emailWorks);

        await service.SendAsync("u1", NotificationType.General, "Hi", "Hello");
        var failed = await db.Notifications.SingleAsync();
        Assert.Equal(NotificationStatus.Failed, failed.Status);
        Assert.Equal(1, failed.RetryCount);

        emailWorks = true;
        var resent = await service.RetryFailedAsync();

        Assert.Equal(1, resent);
        Assert.Equal(NotificationStatus.Sent, (await db.Notifications.SingleAsync()).Status);
    }

    [Fact]
    public async Task Mark_as_read_only_works_for_the_owner()
    {
        using var db = TestData.NewDb();
        await AddUserAsync(db, new NotificationPreference());
        var service = Create(db, () => true);
        await service.SendAsync("u1", NotificationType.General, "Hi", "Hello");
        var id = (await db.Notifications.FirstAsync(n => n.Channel == NotificationChannel.InApp)).NotificationId;

        await Assert.ThrowsAsync<MediCare.Services.Exceptions.NotFoundException>(() => service.MarkAsReadAsync(id, "someone-else"));

        await service.MarkAsReadAsync(id, "u1");
        Assert.Equal(0, await service.GetUnreadCountAsync("u1"));
    }
}
