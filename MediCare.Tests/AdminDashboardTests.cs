
using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services.Implementations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MediCare.Tests
{
    [Collection("Clinic Settings")]
    public class AdminDashboardTests
    {
        [Fact]
        public async Task Dashboard_ShouldReturnCorrectStatistics()
        {
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Assert.Equal("MediCareTestDB",
                context.Database.GetDbConnection().Database);

            var service = ActivatorUtilities
                .CreateInstance<AdminDashboardService>(
                    scope.ServiceProvider);

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var patient = await userManager.FindByEmailAsync(
                "patient.test@medicare.example");

            Assert.NotNull(patient);

            var email =
                $"admin-{Guid.NewGuid():N}@medicare.example";

            var admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = "Dashboard Test Admin",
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

                // Test Unauthorized Access

                var denied = await service
                    .GetStatisticsAsync(patient!.Id);

                Assert.False(denied.IsSuccess);

                // Test General Statistics

                var result = await service
                    .GetStatisticsAsync(admin.Id);

                Assert.True(result.IsSuccess, result.Message);
                Assert.NotNull(result.Data);

                var data = result.Data!;

                Assert.Equal(
                    await context.Patients.CountAsync(),
                    data.TotalPatients);

                Assert.Equal(
                    await context.Doctors.CountAsync(),
                    data.TotalDoctors);

                Assert.Equal(
                    await context.Appointments.CountAsync(),
                    data.TotalAppointments);

                Assert.Equal(
                    await context.Users.CountAsync(),
                    data.TotalUsers);

                // Test Revenue

                var expectedRevenue = await context.Appointments
                    .Where(a =>
                        a.Status == AppointmentStatus.Completed)
                    .SumAsync(a =>
                        (decimal?)a.ConsultationFee) ?? 0m;

                Assert.Equal(expectedRevenue, data.TotalRevenue);

                // Test Monthly Appointments Chart

                var monthlyAppointments = await service
                    .GetMonthlyAppointmentsAsync(admin.Id);

                Assert.True(monthlyAppointments.IsSuccess);
                Assert.NotNull(monthlyAppointments.Data);

                Assert.Equal(6,
                    monthlyAppointments.Data!.Labels.Count);

                Assert.Equal(6,
                    monthlyAppointments.Data.Values.Count);

                // Test Monthly Revenue Chart

                var monthlyRevenue = await service
                    .GetMonthlyRevenueAsync(admin.Id);

                Assert.True(monthlyRevenue.IsSuccess);
                Assert.NotNull(monthlyRevenue.Data);

                Assert.Equal(6,
                    monthlyRevenue.Data!.Labels.Count);

                Assert.Equal(6,
                    monthlyRevenue.Data.Values.Count);

                // Test Appointment Status Chart

                var statusChart = await service
                    .GetAppointmentsByStatusAsync(admin.Id);

                Assert.True(statusChart.IsSuccess);
                Assert.NotNull(statusChart.Data);

                Assert.Equal(
                    Enum.GetValues<AppointmentStatus>().Length,
                    statusChart.Data!.Labels.Count);

                Assert.Equal(
                    (decimal)data.TotalAppointments,
                    statusChart.Data.Values.Sum());

                // Test Specialization Chart

                var specializationChart = await service
                    .GetAppointmentsBySpecializationAsync(admin.Id);

                Assert.True(specializationChart.IsSuccess);
                Assert.NotNull(specializationChart.Data);

                Assert.Equal(
                    specializationChart.Data!.Labels.Count,
                    specializationChart.Data.Values.Count);

                Assert.Equal(
                    (decimal)data.TotalAppointments,
                    specializationChart.Data.Values.Sum());
            }
            finally
            {
                context.ChangeTracker.Clear();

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
