using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Services.DTOs;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services;

public interface INotificationPreferenceService
{
    Task<NotificationPreferenceDto> GetAsync(string userId);
    Task<NotificationPreferenceDto> UpdateAsync(string userId, NotificationPreferenceDto dto);
}

public class NotificationPreferenceService(ApplicationDbContext db) : INotificationPreferenceService
{
    public async Task<NotificationPreferenceDto> GetAsync(string userId)
    {
        var pref = await GetOrCreateAsync(userId);
        return Map(pref);
    }

    public async Task<NotificationPreferenceDto> UpdateAsync(string userId, NotificationPreferenceDto dto)
    {
        var pref = await GetOrCreateAsync(userId);
        pref.EnableInApp = dto.EnableInApp;
        pref.EnableEmail = dto.EnableEmail;
        pref.EnableSMS = dto.EnableSMS;
        pref.EnableAppointmentReminders = dto.EnableAppointmentReminders;
        pref.EnableAppointmentUpdates = dto.EnableAppointmentUpdates;
        pref.EnableMedicalUpdates = dto.EnableMedicalUpdates;
        pref.EnableGeneralNotifications = dto.EnableGeneralNotifications;
        pref.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Map(pref);
    }

    private async Task<NotificationPreference> GetOrCreateAsync(string userId)
    {
        var pref = await db.NotificationPreferences.FirstOrDefaultAsync(p => p.UserId == userId);
        if (pref != null) return pref;

        pref = new NotificationPreference { UserId = userId };
        db.NotificationPreferences.Add(pref);
        await db.SaveChangesAsync();
        return pref;
    }

    private static NotificationPreferenceDto Map(NotificationPreference p) => new()
    {
        EnableInApp = p.EnableInApp,
        EnableEmail = p.EnableEmail,
        EnableSMS = p.EnableSMS,
        EnableAppointmentReminders = p.EnableAppointmentReminders,
        EnableAppointmentUpdates = p.EnableAppointmentUpdates,
        EnableMedicalUpdates = p.EnableMedicalUpdates,
        EnableGeneralNotifications = p.EnableGeneralNotifications
    };
}
