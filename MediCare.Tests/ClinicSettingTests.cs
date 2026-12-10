
using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Services.DTOs.ClinicSettings;
using MediCare.Services.Implementations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MediCare.Tests
{
    [CollectionDefinition("Clinic Settings",
        DisableParallelization = true)]
    public class ClinicSettingsCollection
    {
    }

    [Collection("Clinic Settings")]
    public class ClinicSettingTests
    {
        [Fact]
        public async Task ClinicSettings_ShouldAllowOnlyAdminToUpdate()
        {
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Assert.Equal("MediCareTestDB",
                context.Database.GetDbConnection().Database);

            var service = ActivatorUtilities
                .CreateInstance<ClinicSettingService>(
                    scope.ServiceProvider);

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var original = await context.ClinicSettings
                .AsNoTracking()
                .SingleAsync(s => s.ClinicSettingId == 1);

            var patient = await userManager.FindByEmailAsync(
                "patient.test@medicare.example");

            Assert.NotNull(patient);

            var email =
                $"admin-{Guid.NewGuid():N}@medicare.example";

            var admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = "Test Admin",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var created = await userManager.CreateAsync(admin);

            Assert.True(created.Succeeded);

            try
            {
                var roleResult = await userManager
                    .AddToRoleAsync(admin, "Admin");

                Assert.True(roleResult.Succeeded);

                // Admin Can Read Settings
                var settings = await service
                    .GetSettingsAsync(admin.Id);

                Assert.True(settings.IsSuccess);
                Assert.NotNull(settings.Data);

                // Patient Cannot Read Settings
                var denied = await service
                    .GetSettingsAsync(patient!.Id);

                Assert.False(denied.IsSuccess);

                // Prepare Updated Settings
                var dto = new UpdateClinicSettingDto
                {
                    ClinicName = "MediCare Test Clinic",
                    Email = original.Email,
                    PhoneNumber = original.PhoneNumber,
                    Address = original.Address,
                    LogoUrl = original.LogoUrl,
                    Currency = original.Currency,

                    MaxBookingDaysInAdvance =
                        original.MaxBookingDaysInAdvance,

                    CancellationDeadlineHours =
                        original.CancellationDeadlineHours,

                    RescheduleDeadlineHours =
                        original.RescheduleDeadlineHours,

                    ReminderHoursBeforeAppointment =
                        original.ReminderHoursBeforeAppointment,

                    AllowOnlineAppointments =
                        original.AllowOnlineAppointments,

                    AllowPatientCancellation =
                        original.AllowPatientCancellation,

                    AllowPatientRescheduling =
                        original.AllowPatientRescheduling,

                    MaintenanceMode = original.MaintenanceMode
                };

                // Patient Cannot Update Settings
                var unauthorized = await service
                    .UpdateSettingsAsync(dto, patient.Id);

                Assert.False(unauthorized.IsSuccess);

                // Reject Invalid Settings
                var invalid = await service.UpdateSettingsAsync(
                    new UpdateClinicSettingDto(), admin.Id);

                Assert.False(invalid.IsSuccess);

                // Admin Can Update Settings
                var updated = await service
                    .UpdateSettingsAsync(dto, admin.Id);

                Assert.True(updated.IsSuccess, updated.Message);

                // Verify Database
                var saved = await context.ClinicSettings
                    .AsNoTracking()
                    .SingleAsync(s => s.ClinicSettingId == 1);

                Assert.Equal("MediCare Test Clinic",
                    saved.ClinicName);

                Assert.Equal(admin.Id, saved.UpdatedBy);
                Assert.NotNull(saved.UpdatedAt);
            }
            finally
            {
                // Restore Original Clinic Settings
                context.ChangeTracker.Clear();

                context.ClinicSettings.Update(original);
                await context.SaveChangesAsync();

                context.ChangeTracker.Clear();

                // Delete Temporary Admin
                var savedAdmin = await userManager
                    .FindByIdAsync(admin.Id);

                if (savedAdmin != null)
                {
                    var deleted = await userManager
                        .DeleteAsync(savedAdmin);

                    Assert.True(deleted.Succeeded);
                }
            }
        }
    }
}
