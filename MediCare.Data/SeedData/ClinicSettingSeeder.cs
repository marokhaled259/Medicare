
using MediCare.Data.Context;
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.SeedData
{
    public static class ClinicSettingSeeder
    {
        public static async Task SeedClinicSettingsAsync(
            ApplicationDbContext context)
        {
            // Check if settings already exist
            var exists = await context.ClinicSettings
                .AnyAsync(s => s.ClinicSettingId == 1);

            if (exists)
            {
                return;
            }

            // Create default clinic settings
            var settings = new ClinicSetting
            {
                ClinicSettingId = 1,

                ClinicName = "MediCare",
                Currency = "EGP",

                MaxBookingDaysInAdvance = 30,
                CancellationDeadlineHours = 24,
                RescheduleDeadlineHours = 24,
                ReminderHoursBeforeAppointment = 24,

                AllowOnlineAppointments = false,
                AllowPatientCancellation = true,
                AllowPatientRescheduling = true,
                MaintenanceMode = false,

                CreatedAt = DateTime.UtcNow
            };

            await context.ClinicSettings.AddAsync(settings);

            await context.SaveChangesAsync();
        }
    }
}
