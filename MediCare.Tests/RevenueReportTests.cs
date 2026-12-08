
using System.Text;
using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services.DTOs.Reports;
using MediCare.Services.Implementations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MediCare.Tests
{
    [Collection("Clinic Settings")]
    public class RevenueReportTests
    {
        [Fact]
        public async Task RevenueReport_ShouldCalculateAndExportCorrectly()
        {
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Assert.Equal("MediCareTestDB",
                context.Database.GetDbConnection().Database);

            var service = ActivatorUtilities
                .CreateInstance<RevenueReportService>(
                    scope.ServiceProvider);

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var patient = await context.Patients
                .SingleAsync(p =>
                    p.User.Email == "patient.test@medicare.example");

            var doctor = await context.Doctors
                .SingleAsync(d => d.DoctorId == 1);

            var timeZone = TimeZoneInfo
                .FindSystemTimeZoneById("Egypt Standard Time");

            var now = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, timeZone);

            var testDate = DateOnly
                .FromDateTime(now).AddDays(-2);

            // Find an empty test date
            while (await context.Appointments.AnyAsync(a =>
                a.AppointmentDate == testDate))
            {
                testDate = testDate.AddDays(-1);
            }

            var testReason =
                $"RevenueTest-{Guid.NewGuid():N}";

            var email =
                $"admin-{Guid.NewGuid():N}@medicare.example";

            var admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = "Revenue Test Admin",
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

                // Create Temporary Appointments

                Appointment CreateTestAppointment(
                    int hour,
                    decimal fee,
                    AppointmentStatus status)
                {
                    return new Appointment
                    {
                        DoctorId = doctor.DoctorId,
                        PatientId = patient.PatientId,
                        AppointmentDate = testDate,
                        StartTime = new TimeOnly(hour, 0),
                        EndTime = new TimeOnly(hour, 30),
                        ConsultationFee = fee,
                        Status = status,
                        Type = AppointmentType.InPerson,
                        Reason = testReason,
                        CreatedAt = DateTime.UtcNow
                    };
                }

                context.Appointments.AddRange(
                    CreateTestAppointment(
                        10, 300m,
                        AppointmentStatus.Completed),

                    CreateTestAppointment(
                        11, 450m,
                        AppointmentStatus.Completed),

                    CreateTestAppointment(
                        12, 500m,
                        AppointmentStatus.Pending)
                );

                await context.SaveChangesAsync();

                var filter = new RevenueFilterDto
                {
                    FromDate = testDate,
                    ToDate = testDate,
                    DoctorId = doctor.DoctorId,
                    SpecializationId = doctor.SpecializationId
                };

                // Unauthorized Access

                var denied = await service
                    .GetRevenueReportAsync(
                        filter, patient.UserId);

                Assert.False(denied.IsSuccess);

                // Invalid Date Range

                var invalid = await service
                    .GetRevenueReportAsync(
                        new RevenueFilterDto
                        {
                            FromDate = testDate.AddDays(1),
                            ToDate = testDate
                        },
                        admin.Id);

                Assert.False(invalid.IsSuccess);

                // Calculate Revenue

                var result = await service
                    .GetRevenueReportAsync(filter, admin.Id);

                Assert.True(result.IsSuccess, result.Message);
                Assert.NotNull(result.Data);

                var report = result.Data!;

                Assert.Equal(2, report.CompletedAppointments);

                Assert.Equal(750m, report.TotalRevenue);

                Assert.Equal(
                    375m,
                    report.AverageRevenuePerAppointment);

                // Verify Detailed Reports

                var doctorRevenue =
                    Assert.Single(report.RevenueByDoctor);

                Assert.Equal(750m, doctorRevenue.TotalRevenue);

                var specializationRevenue =
                    Assert.Single(report.RevenueBySpecialization);

                Assert.Equal(
                    750m, specializationRevenue.TotalRevenue);

                var dailyRevenue =
                    Assert.Single(report.DailyRevenue);

                Assert.Equal(testDate, dailyRevenue.Date);
                Assert.Equal(750m, dailyRevenue.TotalRevenue);

                // Verify Unauthorized Export

                var deniedExport = await service
                    .ExportRevenueReportCsvAsync(
                        filter, patient.UserId);

                Assert.False(deniedExport.IsSuccess);

                // Export CSV

                var exported = await service
                    .ExportRevenueReportCsvAsync(
                        filter, admin.Id);

                Assert.True(exported.IsSuccess, exported.Message);
                Assert.NotNull(exported.Data);
                Assert.NotEmpty(exported.Data!);

                var csv = Encoding.UTF8
                    .GetString(exported.Data!);

                Assert.Contains("Total Revenue", csv);
                Assert.Contains("\"Summary\"", csv);
                Assert.Contains("\"Doctor\"", csv);
                Assert.Contains("\"Specialization\"", csv);
                Assert.Contains("\"Daily\"", csv);
                Assert.Contains("750", csv);

                // Verify UTF-8 BOM

                Assert.True(exported.Data!.Length >= 3);
                Assert.Equal((byte)0xEF, exported.Data[0]);
                Assert.Equal((byte)0xBB, exported.Data[1]);
                Assert.Equal((byte)0xBF, exported.Data[2]);
            }
            finally
            {
                // Clean Up Temporary Appointments

                await context.Appointments
                    .Where(a => a.Reason == testReason)
                    .ExecuteDeleteAsync();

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
