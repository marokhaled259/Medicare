using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Services.DTOs;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services;

public interface IClinicSettingService
{
    Task<ClinicSettingDto> GetAsync();
    Task<ClinicSettingDto> UpdateAsync(ClinicSettingDto dto, UserContext admin);
}

public class ClinicSettingService(MediCareDbContext db) : IClinicSettingService
{
    public async Task<ClinicSettingDto> GetAsync() => Map(await GetOrCreateAsync());

    public async Task<ClinicSettingDto> UpdateAsync(ClinicSettingDto dto, UserContext admin)
    {
        var s = await GetOrCreateAsync();
        s.ClinicName = dto.ClinicName;
        s.Email = dto.Email;
        s.PhoneNumber = dto.PhoneNumber;
        s.Address = dto.Address;
        s.Currency = dto.Currency;
        s.MaxBookingDaysInAdvance = dto.MaxBookingDaysInAdvance;
        s.CancellationDeadlineHours = dto.CancellationDeadlineHours;
        s.RescheduleDeadlineHours = dto.RescheduleDeadlineHours;
        s.ReminderHoursBeforeAppointment = dto.ReminderHoursBeforeAppointment;
        s.AllowOnlineAppointments = dto.AllowOnlineAppointments;
        s.AllowPatientCancellation = dto.AllowPatientCancellation;
        s.AllowPatientRescheduling = dto.AllowPatientRescheduling;
        s.MaintenanceMode = dto.MaintenanceMode;
        s.UpdatedAt = DateTime.UtcNow;
        s.UpdatedBy = admin.UserId;
        await db.SaveChangesAsync();
        return Map(s);
    }

    private async Task<ClinicSetting> GetOrCreateAsync()
    {
        var s = await db.ClinicSettings.FirstOrDefaultAsync();
        if (s != null) return s;
        s = new ClinicSetting();
        db.ClinicSettings.Add(s);
        await db.SaveChangesAsync();
        return s;
    }

    private static ClinicSettingDto Map(ClinicSetting s) => new()
    {
        ClinicName = s.ClinicName, Email = s.Email, PhoneNumber = s.PhoneNumber, Address = s.Address,
        Currency = s.Currency, MaxBookingDaysInAdvance = s.MaxBookingDaysInAdvance,
        CancellationDeadlineHours = s.CancellationDeadlineHours, RescheduleDeadlineHours = s.RescheduleDeadlineHours,
        ReminderHoursBeforeAppointment = s.ReminderHoursBeforeAppointment,
        AllowOnlineAppointments = s.AllowOnlineAppointments, AllowPatientCancellation = s.AllowPatientCancellation,
        AllowPatientRescheduling = s.AllowPatientRescheduling, MaintenanceMode = s.MaintenanceMode
    };
}
