
using MediCare.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services.DTOs.Appointments;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Tests
{
    public class AppointmentTests
    {
        [Fact]
        public async Task GetAvailableSlots_ShouldReturnSixSlots()
        {
            // Arrange
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var service = scope.ServiceProvider
                .GetRequiredService<IAppointmentService>();

            var timeZone = TimeZoneInfo
                .FindSystemTimeZoneById("Egypt Standard Time");

            var now = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, timeZone);

            var testDate = DateOnly
                .FromDateTime(now)
                .AddDays(7);

            // Act
            var result = await service
                .GetAvailableSlotsAsync(1, testDate);

            // Assert
            Assert.True(result.IsSuccess, result.Message);
            Assert.NotNull(result.Data);
            Assert.Equal(6, result.Data!.Count);

            Assert.All(result.Data!, slot =>
                Assert.True(slot.IsAvailable));

            Assert.Equal(
                new TimeOnly(10, 0),
                result.Data![0].StartTime);

            Assert.Equal(
                new TimeOnly(13, 0),
                result.Data![5].EndTime);
        }

        [Fact]
        public async Task ConcurrentBooking_ShouldAllowOnlyOneAppointment()
        {
            // Arrange
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Assert.Equal("MediCareTestDB",
                context.Database.GetDbConnection().Database);

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var service = scope.ServiceProvider
                .GetRequiredService<IAppointmentService>();

            var patient = await userManager.FindByEmailAsync(
                "patient.test@medicare.example");

            Assert.NotNull(patient);

            var timeZone = TimeZoneInfo
                .FindSystemTimeZoneById("Egypt Standard Time");

            var now = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, timeZone);

            var testDate = DateOnly
                .FromDateTime(now)
                .AddDays(8);

            var slotsResult = await service
                .GetAvailableSlotsAsync(1, testDate);

            Assert.True(slotsResult.IsSuccess, slotsResult.Message);

            var freeSlot = slotsResult.Data?
                .FirstOrDefault(s => s.IsAvailable);

            Assert.NotNull(freeSlot);

            var testTime = freeSlot!.StartTime;
            var testReason = $"ConcurrentTest-{Guid.NewGuid():N}";

            var gate = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);

            async Task<bool> TryBookingAsync()
            {
                using var bookingScope = provider.CreateScope();

                var bookingService = bookingScope.ServiceProvider
                    .GetRequiredService<IAppointmentService>();

                var dto = new CreateAppointmentDto
                {
                    DoctorId = 1,
                    AppointmentDate = testDate,
                    StartTime = testTime,
                    Type = AppointmentType.InPerson,
                    Reason = testReason
                };

                await gate.Task;

                var result = await bookingService
                    .CreateAppointmentAsync(dto, patient!.Id);

                if (!result.IsSuccess)
                {
                    Assert.True(
                        result.Message ==
                            "The selected time slot is not available." ||
                        result.Message.StartsWith("Booking conflict.") ||
                        result.Message ==
                            "You already have an appointment at this time.",
                        result.Message);
                }

                return result.IsSuccess;
            }

            try
            {
                // Act
                var requestA = TryBookingAsync();
                var requestB = TryBookingAsync();

                gate.SetResult(true);

                var results = await Task.WhenAll(
                    requestA, requestB);

                // Assert
                Assert.Equal(1, results.Count(r => r));
                Assert.Equal(1, results.Count(r => !r));

                var savedAppointments = await context.Appointments
                    .CountAsync(a =>
                        a.DoctorId == 1 &&
                        a.AppointmentDate == testDate &&
                        a.StartTime == testTime &&
                        (a.Status == AppointmentStatus.Pending ||
                         a.Status == AppointmentStatus.Confirmed ||
                         a.Status == AppointmentStatus.InProgress));

                Assert.Equal(1, savedAppointments);
            }
            finally
            {
                // Clean up only this test's appointments
                await context.Appointments
                    .Where(a =>
                        a.DoctorId == 1 &&
                        a.AppointmentDate == testDate &&
                        a.StartTime == testTime &&
                        a.Reason == testReason)
                    .ExecuteDeleteAsync();
            }
        }

        [Fact]
        public async Task GetAppointmentById_ShouldReturnAppointment()
        {
            // Arrange
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var service = scope.ServiceProvider
                .GetRequiredService<IAppointmentService>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var patient = await userManager.FindByEmailAsync(
                "patient.test@medicare.example");

            Assert.NotNull(patient);

            // Act
            var result = await service
                .GetAppointmentByIdAsync(1, patient!.Id);

            // Assert
            Assert.True(result.IsSuccess, result.Message);
            Assert.NotNull(result.Data);

            Assert.Equal(1, result.Data!.AppointmentId);
            Assert.Equal(1, result.Data.DoctorId);
            Assert.Equal("Test Doctor", result.Data.DoctorName);
            Assert.Equal("Test Patient", result.Data.PatientName);
            Assert.Equal(300m, result.Data.ConsultationFee);
            Assert.Equal(AppointmentStatus.Pending, result.Data.Status);
        }

        [Fact]
        public async Task GetAppointmentById_ShouldDenyUnauthorizedPatient()
        {
            // Arrange
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Assert.Equal("MediCareTestDB",
                context.Database.GetDbConnection().Database);

            var service = scope.ServiceProvider
                .GetRequiredService<IAppointmentService>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var email = $"other-{Guid.NewGuid():N}@medicare.example";

            var otherPatient = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = "Other Test Patient",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await userManager
                .CreateAsync(otherPatient);

            Assert.True(createResult.Succeeded,
                string.Join(", ",
                    createResult.Errors.Select(e => e.Description)));

            try
            {
                var roleResult = await userManager
                    .AddToRoleAsync(otherPatient, "Patient");

                Assert.True(roleResult.Succeeded);

                // Act
                var result = await service
                    .GetAppointmentByIdAsync(1, otherPatient.Id);

                // Assert
                Assert.False(result.IsSuccess);
                Assert.Null(result.Data);

                Assert.Equal(
                    "Appointment not found or access denied.",
                    result.Message);
            }
            finally
            {
                // Clean up temporary user
                var deleteResult = await userManager
                    .DeleteAsync(otherPatient);

                Assert.True(deleteResult.Succeeded);
            }
        }

        [Fact]
        public async Task GetAppointments_ShouldApplyFilteringAndPagination()
        {
            // Arrange
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var service = scope.ServiceProvider
                .GetRequiredService<IAppointmentService>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var patient = await userManager.FindByEmailAsync(
                "patient.test@medicare.example");

            Assert.NotNull(patient);

            var filter = new AppointmentFilterDto
            {
                DoctorId = 1,
                Status = AppointmentStatus.Pending,
                Type = AppointmentType.InPerson,
                SearchTerm = "Test Doctor",
                PageNumber = 1,
                PageSize = 2
            };

            // Act
            var result = await service
                .GetAppointmentsAsync(filter, patient!.Id);

            // Assert
            Assert.True(result.IsSuccess, result.Message);
            Assert.NotNull(result.Data);

            Assert.Equal(1, result.Data!.PageNumber);
            Assert.Equal(2, result.Data.PageSize);

            Assert.True(result.Data.TotalCount > 2);
            Assert.Equal(2, result.Data.Items.Count);
            Assert.True(result.Data.HasNextPage);
            Assert.False(result.Data.HasPreviousPage);

            Assert.All(result.Data.Items, appointment =>
            {
                Assert.Equal(1, appointment.DoctorId);

                Assert.Equal(
                    AppointmentStatus.Pending,
                    appointment.Status);

                Assert.Equal(
                    AppointmentType.InPerson,
                    appointment.Type);

                Assert.Contains(
                    "Test Doctor",
                    appointment.DoctorName);
            });

            // Test Second Page
            filter.PageNumber = 2;

            var secondPage = await service
                .GetAppointmentsAsync(filter, patient.Id);

            Assert.True(secondPage.IsSuccess, secondPage.Message);
            Assert.NotNull(secondPage.Data);

            Assert.Equal(2, secondPage.Data!.PageNumber);
            Assert.True(secondPage.Data.HasPreviousPage);

            Assert.Equal(
                result.Data.TotalCount,
                secondPage.Data.TotalCount);

            Assert.NotEmpty(secondPage.Data.Items);

            var firstPageIds = result.Data.Items
                .Select(a => a.AppointmentId);

            var secondPageIds = secondPage.Data.Items
                .Select(a => a.AppointmentId);

            Assert.Empty(
                firstPageIds.Intersect(secondPageIds));
        }

        [Fact]
        public async Task CancelAppointment_ShouldReleaseTimeSlot()
        {
            // Arrange
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Assert.Equal("MediCareTestDB",
                context.Database.GetDbConnection().Database);

            var service = scope.ServiceProvider
                .GetRequiredService<IAppointmentService>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var patient = await userManager.FindByEmailAsync(
                "patient.test@medicare.example");

            Assert.NotNull(patient);

            var timeZone = TimeZoneInfo
                .FindSystemTimeZoneById("Egypt Standard Time");

            var now = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, timeZone);

            var testDate = DateOnly
                .FromDateTime(now)
                .AddDays(9);

            var slots = await service
                .GetAvailableSlotsAsync(1, testDate);

            Assert.True(slots.IsSuccess, slots.Message);

            var freeSlot = slots.Data?
                .FirstOrDefault(s => s.IsAvailable);

            Assert.NotNull(freeSlot);

            var testReason = $"CancelTest-{Guid.NewGuid():N}";

            try
            {
                // Create Temporary Appointment
                var createDto = new CreateAppointmentDto
                {
                    DoctorId = 1,
                    AppointmentDate = testDate,
                    StartTime = freeSlot!.StartTime,
                    Type = AppointmentType.InPerson,
                    Reason = testReason
                };

                var created = await service
                    .CreateAppointmentAsync(createDto, patient!.Id);

                Assert.True(created.IsSuccess, created.Message);
                Assert.NotNull(created.Data);

                int appointmentId = created.Data!.AppointmentId;

                // Act
                var cancelDto = new CancelAppointmentDto
                {
                    AppointmentId = appointmentId,
                    CancellationReason = "Cancellation testing"
                };

                var result = await service
                    .CancelAppointmentAsync(cancelDto, patient.Id);

                // Assert
                Assert.True(result.IsSuccess, result.Message);
                Assert.True(result.Data);

                var appointment = await context.Appointments
                    .AsNoTracking()
                    .SingleAsync(a =>
                        a.AppointmentId == appointmentId);

                Assert.Equal(
                    AppointmentStatus.Cancelled,
                    appointment.Status);

                Assert.Equal(
                    "Cancellation testing",
                    appointment.CancellationReason);

                Assert.NotNull(appointment.CancelledAt);

                // Verify That The Slot Is Available Again
                var updatedSlots = await service
                    .GetAvailableSlotsAsync(1, testDate);

                Assert.True(
                    updatedSlots.IsSuccess,
                    updatedSlots.Message);

                Assert.NotNull(updatedSlots.Data);

                Assert.Contains(updatedSlots.Data!, s =>
                    s.StartTime == freeSlot.StartTime &&
                    s.IsAvailable);
            }
            finally
            {
                // Clean Up Temporary Appointment
                await context.Appointments
                    .Where(a => a.Reason == testReason)
                    .ExecuteDeleteAsync();
            }
        }

        [Fact]
        public async Task RescheduleAppointment_ShouldUpdateTimeSlot()
        {
            // Arrange
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Assert.Equal("MediCareTestDB",
                context.Database.GetDbConnection().Database);

            var service = scope.ServiceProvider
                .GetRequiredService<IAppointmentService>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var patient = await userManager.FindByEmailAsync(
                "patient.test@medicare.example");

            Assert.NotNull(patient);

            var timeZone = TimeZoneInfo
                .FindSystemTimeZoneById("Egypt Standard Time");

            var now = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, timeZone);

            var oldDate = DateOnly.FromDateTime(now).AddDays(10);
            var newDate = DateOnly.FromDateTime(now).AddDays(11);

            // Get Available Slots
            var oldSlots = await service
                .GetAvailableSlotsAsync(1, oldDate);

            var newSlots = await service
                .GetAvailableSlotsAsync(1, newDate);

            Assert.True(oldSlots.IsSuccess, oldSlots.Message);
            Assert.True(newSlots.IsSuccess, newSlots.Message);

            var oldSlot = oldSlots.Data?
                .FirstOrDefault(s => s.IsAvailable);

            var newSlot = newSlots.Data?
                .FirstOrDefault(s => s.IsAvailable);

            Assert.NotNull(oldSlot);
            Assert.NotNull(newSlot);

            var testReason = $"RescheduleTest-{Guid.NewGuid():N}";

            try
            {
                // Create Temporary Appointment
                var createDto = new CreateAppointmentDto
                {
                    DoctorId = 1,
                    AppointmentDate = oldDate,
                    StartTime = oldSlot!.StartTime,
                    Type = AppointmentType.InPerson,
                    Reason = testReason
                };

                var created = await service
                    .CreateAppointmentAsync(createDto, patient!.Id);

                Assert.True(created.IsSuccess, created.Message);
                Assert.NotNull(created.Data);

                int appointmentId = created.Data!.AppointmentId;

                // Act
                var rescheduleDto = new RescheduleAppointmentDto
                {
                    AppointmentId = appointmentId,
                    NewAppointmentDate = newDate,
                    NewStartTime = newSlot!.StartTime
                };

                var result = await service
                    .RescheduleAppointmentAsync(
                        rescheduleDto, patient.Id);

                // Assert
                Assert.True(result.IsSuccess, result.Message);
                Assert.NotNull(result.Data);

                Assert.Equal(
                    appointmentId,
                    result.Data!.AppointmentId);

                Assert.Equal(
                    newDate,
                    result.Data.AppointmentDate);

                Assert.Equal(
                    newSlot.StartTime,
                    result.Data.StartTime);

                Assert.Equal(
                    newSlot.EndTime,
                    result.Data.EndTime);

                Assert.Equal(
                    AppointmentStatus.Pending,
                    result.Data.Status);

                Assert.Equal(
                    created.Data.ConsultationFee,
                    result.Data.ConsultationFee);

                // Verify Database
                var saved = await context.Appointments
                    .AsNoTracking()
                    .SingleAsync(a =>
                        a.AppointmentId == appointmentId);

                Assert.Equal(newDate, saved.AppointmentDate);
                Assert.Equal(newSlot.StartTime, saved.StartTime);
                Assert.Equal(newSlot.EndTime, saved.EndTime);
                Assert.NotNull(saved.UpdatedAt);

                // Verify Old Slot
                var updatedOldSlots = await service
                    .GetAvailableSlotsAsync(1, oldDate);

                Assert.True(updatedOldSlots.IsSuccess);
                Assert.NotNull(updatedOldSlots.Data);

                Assert.Contains(updatedOldSlots.Data!, s =>
                    s.StartTime == oldSlot.StartTime &&
                    s.IsAvailable);

                // Verify New Slot
                var updatedNewSlots = await service
                    .GetAvailableSlotsAsync(1, newDate);

                Assert.True(updatedNewSlots.IsSuccess);
                Assert.NotNull(updatedNewSlots.Data);

                Assert.Contains(updatedNewSlots.Data!, s =>
                    s.StartTime == newSlot.StartTime &&
                    !s.IsAvailable);
            }
            finally
            {
                // Clean Up Temporary Appointment
                await context.Appointments
                    .Where(a => a.Reason == testReason)
                    .ExecuteDeleteAsync();
            }
        }

        [Theory]
        [InlineData(AppointmentStatus.Confirmed)]
        [InlineData(AppointmentStatus.Rejected)]
        public async Task UpdateAppointmentStatus_ShouldUpdateStatus(
            AppointmentStatus newStatus)
        {
            // Arrange
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Assert.Equal("MediCareTestDB",
                context.Database.GetDbConnection().Database);

            var service = scope.ServiceProvider
                .GetRequiredService<IAppointmentService>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var patient = await userManager.FindByEmailAsync(
                "patient.test@medicare.example");

            var doctor = await userManager.FindByEmailAsync(
                "doctor.test@medicare.example");

            Assert.NotNull(patient);
            Assert.NotNull(doctor);

            var timeZone = TimeZoneInfo
                .FindSystemTimeZoneById("Egypt Standard Time");

            var now = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, timeZone);

            var testDate = DateOnly
                .FromDateTime(now)
                .AddDays(12);

            var slots = await service
                .GetAvailableSlotsAsync(1, testDate);

            Assert.True(slots.IsSuccess, slots.Message);

            var freeSlot = slots.Data?
                .FirstOrDefault(s => s.IsAvailable);

            Assert.NotNull(freeSlot);

            var testReason = $"StatusTest-{Guid.NewGuid():N}";

            try
            {
                // Create Temporary Appointment
                var createDto = new CreateAppointmentDto
                {
                    DoctorId = 1,
                    AppointmentDate = testDate,
                    StartTime = freeSlot!.StartTime,
                    Type = AppointmentType.InPerson,
                    Reason = testReason
                };

                var created = await service
                    .CreateAppointmentAsync(createDto, patient!.Id);

                Assert.True(created.IsSuccess, created.Message);
                Assert.NotNull(created.Data);

                int appointmentId = created.Data!.AppointmentId;

                // Test Invalid Status Transition
                var invalidResult = await service
                    .UpdateAppointmentStatusAsync(
                        new UpdateAppointmentStatusDto
                        {
                            AppointmentId = appointmentId,
                            Status = AppointmentStatus.Completed
                        },
                        doctor!.Id);

                Assert.False(invalidResult.IsSuccess);

                // Test Unauthorized Patient
                var unauthorizedResult = await service
                    .UpdateAppointmentStatusAsync(
                        new UpdateAppointmentStatusDto
                        {
                            AppointmentId = appointmentId,
                            Status = newStatus
                        },
                        patient.Id);

                Assert.False(unauthorizedResult.IsSuccess);

                // Update Status By Doctor
                var updateDto = new UpdateAppointmentStatusDto
                {
                    AppointmentId = appointmentId,
                    Status = newStatus,
                    Notes = "Status update testing"
                };

                // Act
                var result = await service
                    .UpdateAppointmentStatusAsync(
                        updateDto, doctor.Id);

                // Assert
                Assert.True(result.IsSuccess, result.Message);
                Assert.NotNull(result.Data);
                Assert.Equal(newStatus, result.Data!.Status);

                // Verify Database
                var saved = await context.Appointments
                    .AsNoTracking()
                    .SingleAsync(a =>
                        a.AppointmentId == appointmentId);

                Assert.Equal(newStatus, saved.Status);
                Assert.NotNull(saved.UpdatedAt);

                Assert.Equal(
                    "Status update testing",
                    saved.Notes);

                // Verify Slot Availability
                var updatedSlots = await service
                    .GetAvailableSlotsAsync(1, testDate);

                Assert.True(updatedSlots.IsSuccess);
                Assert.NotNull(updatedSlots.Data);

                Assert.Contains(updatedSlots.Data!, s =>
                    s.StartTime == freeSlot.StartTime &&
                    s.IsAvailable ==
                        (newStatus == AppointmentStatus.Rejected));
            }
            finally
            {
                // Clean Up Temporary Appointment
                await context.Appointments
                    .Where(a => a.Reason == testReason)
                    .ExecuteDeleteAsync();
            }
        }

        [Theory]
        [InlineData(AppointmentStatus.InProgress,
                    AppointmentStatus.Completed)]
        [InlineData(AppointmentStatus.Confirmed,
                    AppointmentStatus.NoShow)]
        public async Task UpdateAppointmentStatus_ShouldFinishAppointment(
            AppointmentStatus initialStatus,
            AppointmentStatus newStatus)
        {
            // Arrange
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Assert.Equal("MediCareTestDB",
                context.Database.GetDbConnection().Database);

            var service = scope.ServiceProvider
                .GetRequiredService<IAppointmentService>();

            var doctor = await context.Doctors
                .SingleAsync(d => d.DoctorId == 1);

            var patient = await context.Patients
                .SingleAsync(p =>
                    p.User.Email == "patient.test@medicare.example");

            var timeZone = TimeZoneInfo
                .FindSystemTimeZoneById("Egypt Standard Time");

            var now = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, timeZone);

            var testReason = $"FinishTest-{Guid.NewGuid():N}";

            var appointment = new Appointment
            {
                DoctorId = doctor.DoctorId,
                PatientId = patient.PatientId,
                AppointmentDate = DateOnly
                    .FromDateTime(now).AddDays(-1),
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(8, 30),
                ConsultationFee = doctor.ConsultationFee,
                Status = initialStatus,
                Type = AppointmentType.InPerson,
                Reason = testReason,
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            };

            try
            {
                context.Appointments.Add(appointment);
                await context.SaveChangesAsync();

                var dto = new UpdateAppointmentStatusDto
                {
                    AppointmentId = appointment.AppointmentId,
                    Status = newStatus,
                    Notes = "Finish appointment testing"
                };

                // Act
                var result = await service
                    .UpdateAppointmentStatusAsync(
                        dto, doctor.UserId);

                // Assert
                Assert.True(result.IsSuccess, result.Message);
                Assert.NotNull(result.Data);
                Assert.Equal(newStatus, result.Data!.Status);

                var saved = await context.Appointments
                    .AsNoTracking()
                    .SingleAsync(a =>
                        a.AppointmentId == appointment.AppointmentId);

                Assert.Equal(newStatus, saved.Status);
                Assert.NotNull(saved.UpdatedAt);

                // Prevent reopening a finished appointment
                var invalidResult = await service
                    .UpdateAppointmentStatusAsync(
                        new UpdateAppointmentStatusDto
                        {
                            AppointmentId = appointment.AppointmentId,
                            Status = AppointmentStatus.Confirmed
                        },
                        doctor.UserId);

                Assert.False(invalidResult.IsSuccess);
            }
            finally
            {
                // Clean Up
                await context.Appointments
                    .Where(a => a.Reason == testReason)
                    .ExecuteDeleteAsync();
            }
        }

        [Fact]
        public async Task UpdateAppointmentStatus_ShouldStartAppointment()
        {
            // Arrange
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Assert.Equal("MediCareTestDB",
                context.Database.GetDbConnection().Database);

            var service = scope.ServiceProvider
                .GetRequiredService<IAppointmentService>();

            var doctor = await context.Doctors
                .SingleAsync(d => d.DoctorId == 1);

            var patient = await context.Patients
                .SingleAsync(p =>
                    p.User.Email == "patient.test@medicare.example");

            var timeZone = TimeZoneInfo
                .FindSystemTimeZoneById("Egypt Standard Time");

            var now = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, timeZone);

            var today = DateOnly.FromDateTime(now);

            var startDateTime = now.AddMinutes(-5);
            var endDateTime = now.AddMinutes(25);

            if (startDateTime.Date != now.Date)
                startDateTime = now.Date;

            if (endDateTime.Date != now.Date)
                endDateTime = now.Date.AddDays(1).AddSeconds(-1);

            var testReason = $"StartTest-{Guid.NewGuid():N}";

            var appointment = new Appointment
            {
                DoctorId = doctor.DoctorId,
                PatientId = patient.PatientId,
                AppointmentDate = today,
                StartTime = TimeOnly.FromDateTime(startDateTime),
                EndTime = TimeOnly.FromDateTime(endDateTime),
                ConsultationFee = doctor.ConsultationFee,
                Status = AppointmentStatus.Confirmed,
                Type = AppointmentType.InPerson,
                Reason = testReason,
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            };

            try
            {
                context.Appointments.Add(appointment);
                await context.SaveChangesAsync();

                var dto = new UpdateAppointmentStatusDto
                {
                    AppointmentId = appointment.AppointmentId,
                    Status = AppointmentStatus.InProgress,
                    Notes = "Appointment started"
                };

                // Act
                var result = await service
                    .UpdateAppointmentStatusAsync(
                        dto, doctor.UserId);

                // Assert
                Assert.True(result.IsSuccess, result.Message);
                Assert.NotNull(result.Data);

                Assert.Equal(
                    AppointmentStatus.InProgress,
                    result.Data!.Status);

                // Verify Database
                var saved = await context.Appointments
                    .AsNoTracking()
                    .SingleAsync(a =>
                        a.AppointmentId == appointment.AppointmentId);

                Assert.Equal(
                    AppointmentStatus.InProgress,
                    saved.Status);

                Assert.NotNull(saved.UpdatedAt);
                Assert.Equal("Appointment started", saved.Notes);
            }
            finally
            {
                // Clean Up
                await context.Appointments
                    .Where(a => a.Reason == testReason)
                    .ExecuteDeleteAsync();
            }
        }

        [Fact]
        public async Task CancelAppointment_ShouldRejectLateCancellation()
        {
            // Arrange
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Assert.Equal("MediCareTestDB",
                context.Database.GetDbConnection().Database);

            var service = scope.ServiceProvider
                .GetRequiredService<IAppointmentService>();

            var doctor = await context.Doctors
                .SingleAsync(d => d.DoctorId == 1);

            var patient = await context.Patients
                .SingleAsync(p =>
                    p.User.Email == "patient.test@medicare.example");

            var settings = await context.ClinicSettings
                .SingleAsync(s => s.ClinicSettingId == 1);

            Assert.True(settings.AllowPatientCancellation);
            Assert.Equal(24, settings.CancellationDeadlineHours);

            var timeZone = TimeZoneInfo
                .FindSystemTimeZoneById("Egypt Standard Time");

            var now = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, timeZone);

            var start = now.AddHours(2);

            if (start.Date != start.AddMinutes(30).Date)
            {
                start = start.Date.AddDays(1).AddMinutes(15);
            }

            var testReason = $"LateCancelTest-{Guid.NewGuid():N}";

            var appointment = new Appointment
            {
                DoctorId = doctor.DoctorId,
                PatientId = patient.PatientId,
                AppointmentDate = DateOnly.FromDateTime(start),
                StartTime = TimeOnly.FromDateTime(start),
                EndTime = TimeOnly.FromDateTime(
                    start.AddMinutes(30)),
                ConsultationFee = doctor.ConsultationFee,
                Status = AppointmentStatus.Confirmed,
                Type = AppointmentType.InPerson,
                Reason = testReason,
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                context.Appointments.Add(appointment);
                await context.SaveChangesAsync();

                var dto = new CancelAppointmentDto
                {
                    AppointmentId = appointment.AppointmentId,
                    CancellationReason = "Late cancellation test"
                };

                // Act
                var result = await service
                    .CancelAppointmentAsync(dto, patient.UserId);

                // Assert
                Assert.False(result.IsSuccess);

                Assert.Contains(
                    "24 hours in advance",
                    result.Message);

                // Verify Database
                var saved = await context.Appointments
                    .AsNoTracking()
                    .SingleAsync(a =>
                        a.AppointmentId == appointment.AppointmentId);

                Assert.Equal(
                    AppointmentStatus.Confirmed,
                    saved.Status);

                Assert.Null(saved.CancelledAt);
            }
            finally
            {
                // Clean Up
                await context.Appointments
                    .Where(a => a.Reason == testReason)
                    .ExecuteDeleteAsync();
            }
        }

        [Fact]
        public async Task RescheduleAppointment_ShouldRejectLateRescheduling()
        {
            // Arrange
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Assert.Equal("MediCareTestDB",
                context.Database.GetDbConnection().Database);

            var service = scope.ServiceProvider
                .GetRequiredService<IAppointmentService>();

            var doctor = await context.Doctors
                .SingleAsync(d => d.DoctorId == 1);

            var patient = await context.Patients
                .SingleAsync(p =>
                    p.User.Email == "patient.test@medicare.example");

            var settings = await context.ClinicSettings
                .SingleAsync(s => s.ClinicSettingId == 1);

            Assert.True(settings.AllowPatientRescheduling);
            Assert.Equal(24, settings.RescheduleDeadlineHours);

            var timeZone = TimeZoneInfo
                .FindSystemTimeZoneById("Egypt Standard Time");

            var now = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, timeZone);

            var start = now.AddHours(2);

            if (start.Date != start.AddMinutes(30).Date)
            {
                start = start.Date.AddDays(1).AddMinutes(15);
            }

            var testReason = $"LateRescheduleTest-{Guid.NewGuid():N}";

            var appointment = new Appointment
            {
                DoctorId = doctor.DoctorId,
                PatientId = patient.PatientId,
                AppointmentDate = DateOnly.FromDateTime(start),
                StartTime = TimeOnly.FromDateTime(start),
                EndTime = TimeOnly.FromDateTime(start.AddMinutes(30)),
                ConsultationFee = doctor.ConsultationFee,
                Status = AppointmentStatus.Confirmed,
                Type = AppointmentType.InPerson,
                Reason = testReason,
                CreatedAt = DateTime.UtcNow
            };

            var originalDate = appointment.AppointmentDate;
            var originalStart = appointment.StartTime;
            var originalEnd = appointment.EndTime;

            try
            {
                context.Appointments.Add(appointment);
                await context.SaveChangesAsync();

                var dto = new RescheduleAppointmentDto
                {
                    AppointmentId = appointment.AppointmentId,
                    NewAppointmentDate = originalDate.AddDays(3),
                    NewStartTime = new TimeOnly(10, 0)
                };

                // Act
                var result = await service
                    .RescheduleAppointmentAsync(dto, patient.UserId);

                // Assert
                Assert.False(result.IsSuccess);

                Assert.Contains(
                    "24 hours in advance",
                    result.Message);

                // Verify Database
                var saved = await context.Appointments
                    .AsNoTracking()
                    .SingleAsync(a =>
                        a.AppointmentId == appointment.AppointmentId);

                Assert.Equal(originalDate, saved.AppointmentDate);
                Assert.Equal(originalStart, saved.StartTime);
                Assert.Equal(originalEnd, saved.EndTime);

                Assert.Equal(
                    AppointmentStatus.Confirmed,
                    saved.Status);
            }
            finally
            {
                // Clean Up
                await context.Appointments
                    .Where(a => a.Reason == testReason)
                    .ExecuteDeleteAsync();
            }
        }

        [Fact]
        public async Task RescheduleAppointment_ShouldRejectBookedSlot()
        {
            // Arrange
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Assert.Equal("MediCareTestDB",
                context.Database.GetDbConnection().Database);

            var service = scope.ServiceProvider
                .GetRequiredService<IAppointmentService>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var patient = await userManager.FindByEmailAsync(
                "patient.test@medicare.example");

            Assert.NotNull(patient);

            var timeZone = TimeZoneInfo
                .FindSystemTimeZoneById("Egypt Standard Time");

            var now = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, timeZone);

            var testDate = DateOnly
                .FromDateTime(now).AddDays(13);

            var slots = await service
                .GetAvailableSlotsAsync(1, testDate);

            Assert.True(slots.IsSuccess, slots.Message);
            Assert.NotNull(slots.Data);

            var freeSlots = slots.Data!
                .Where(s => s.IsAvailable)
                .Take(2)
                .ToList();

            Assert.Equal(2, freeSlots.Count);

            var testReason = $"BookedSlotTest-{Guid.NewGuid():N}";

            try
            {
                // Create First Appointment
                var first = await service.CreateAppointmentAsync(
                    new CreateAppointmentDto
                    {
                        DoctorId = 1,
                        AppointmentDate = testDate,
                        StartTime = freeSlots[0].StartTime,
                        Type = AppointmentType.InPerson,
                        Reason = testReason
                    },
                    patient!.Id);

                Assert.True(first.IsSuccess, first.Message);
                Assert.NotNull(first.Data);

                // Create Second Appointment
                var second = await service.CreateAppointmentAsync(
                    new CreateAppointmentDto
                    {
                        DoctorId = 1,
                        AppointmentDate = testDate,
                        StartTime = freeSlots[1].StartTime,
                        Type = AppointmentType.InPerson,
                        Reason = testReason
                    },
                    patient.Id);

                Assert.True(second.IsSuccess, second.Message);
                Assert.NotNull(second.Data);

                // Try Rescheduling To Booked Slot
                var dto = new RescheduleAppointmentDto
                {
                    AppointmentId = first.Data!.AppointmentId,
                    NewAppointmentDate = testDate,
                    NewStartTime = freeSlots[1].StartTime
                };

                // Act
                var result = await service
                    .RescheduleAppointmentAsync(dto, patient.Id);

                // Assert
                Assert.False(result.IsSuccess);

                Assert.Equal(
                    "The selected time slot is not available.",
                    result.Message);

                // Verify Original Appointment
                var saved = await context.Appointments
                    .AsNoTracking()
                    .SingleAsync(a =>
                        a.AppointmentId == first.Data.AppointmentId);

                Assert.Equal(testDate, saved.AppointmentDate);
                Assert.Equal(freeSlots[0].StartTime, saved.StartTime);
                Assert.Equal(freeSlots[0].EndTime, saved.EndTime);
                Assert.Equal(AppointmentStatus.Pending, saved.Status);
            }
            finally
            {
                // Clean Up Temporary Appointments
                await context.Appointments
                    .Where(a => a.Reason == testReason)
                    .ExecuteDeleteAsync();
            }
        }

        [Fact]
        public async Task CreateAppointment_ShouldRejectDoctorVacation()
        {
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Assert.Equal("MediCareTestDB",
                context.Database.GetDbConnection().Database);

            var service = scope.ServiceProvider
                .GetRequiredService<IAppointmentService>();

            var patient = await context.Patients
                .SingleAsync(p =>
                    p.User.Email == "patient.test@medicare.example");

            var timeZone = TimeZoneInfo
                .FindSystemTimeZoneById("Egypt Standard Time");

            var now = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, timeZone);

            var testDate = DateOnly
                .FromDateTime(now).AddDays(14);

            var before = await service
                .GetAvailableSlotsAsync(1, testDate);

            Assert.True(before.IsSuccess, before.Message);

            Assert.Contains(before.Data!, s =>
                s.StartTime == new TimeOnly(10, 0) &&
                s.IsAvailable);

            var testReason = $"VacationTest-{Guid.NewGuid():N}";

            var vacation = new DoctorVacation
            {
                DoctorId = 1,
                StartDate = testDate,
                EndDate = testDate,
                Reason = testReason,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                context.DoctorVacations.Add(vacation);
                await context.SaveChangesAsync();

                // Check Available Slots
                var slots = await service
                    .GetAvailableSlotsAsync(1, testDate);

                Assert.True(slots.IsSuccess, slots.Message);
                Assert.NotNull(slots.Data);
                Assert.Empty(slots.Data!);

                // Try Booking During Vacation
                var result = await service.CreateAppointmentAsync(
                    new CreateAppointmentDto
                    {
                        DoctorId = 1,
                        AppointmentDate = testDate,
                        StartTime = new TimeOnly(10, 0),
                        Type = AppointmentType.InPerson,
                        Reason = testReason
                    },
                    patient.UserId);

                Assert.False(result.IsSuccess);

                Assert.Equal(
                    "The selected time slot is not available.",
                    result.Message);

                Assert.False(await context.Appointments
                    .AnyAsync(a => a.Reason == testReason));
            }
            finally
            {
                // Clean Up Test Data
                await context.Appointments
                    .Where(a => a.Reason == testReason)
                    .ExecuteDeleteAsync();

                await context.DoctorVacations
                    .Where(v => v.Reason == testReason)
                    .ExecuteDeleteAsync();
            }
        }

        [Theory]
        [InlineData(15, 18,
            "The selected time slot is not available.")]
        [InlineData(-1, 10,
            "Cannot book appointments in the past.")]
        public async Task CreateAppointment_ShouldRejectInvalidTime(
            int daysOffset,
            int hour,
            string expectedMessage)
        {
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Assert.Equal("MediCareTestDB",
                context.Database.GetDbConnection().Database);

            var service = scope.ServiceProvider
                .GetRequiredService<IAppointmentService>();

            var patient = await context.Patients
                .SingleAsync(p =>
                    p.User.Email == "patient.test@medicare.example");

            var timeZone = TimeZoneInfo
                .FindSystemTimeZoneById("Egypt Standard Time");

            var now = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, timeZone);

            var testDate = DateOnly
                .FromDateTime(now).AddDays(daysOffset);

            var testReason = $"InvalidTimeTest-{Guid.NewGuid():N}";

            try
            {
                var dto = new CreateAppointmentDto
                {
                    DoctorId = 1,
                    AppointmentDate = testDate,
                    StartTime = new TimeOnly(hour, 0),
                    Type = AppointmentType.InPerson,
                    Reason = testReason
                };

                // Act
                var result = await service
                    .CreateAppointmentAsync(dto, patient.UserId);

                // Assert
                Assert.False(result.IsSuccess);

                Assert.Equal(expectedMessage, result.Message);

                Assert.False(await context.Appointments
                    .AnyAsync(a => a.Reason == testReason));
            }
            finally
            {
                await context.Appointments
                    .Where(a => a.Reason == testReason)
                    .ExecuteDeleteAsync();
            }
        }

        [Fact]
        public async Task CreateAppointment_ShouldRejectPatientOverlap()
        {
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Assert.Equal("MediCareTestDB",
                context.Database.GetDbConnection().Database);

            var service = scope.ServiceProvider
                .GetRequiredService<IAppointmentService>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var patient = await context.Patients
                .SingleAsync(p =>
                    p.User.Email == "patient.test@medicare.example");

            var firstDoctor = await context.Doctors
                .SingleAsync(d => d.DoctorId == 1);

            var timeZone = TimeZoneInfo
                .FindSystemTimeZoneById("Egypt Standard Time");

            var now = TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, timeZone);

            var testDate = DateOnly
                .FromDateTime(now).AddDays(16);

            var slots = await service
                .GetAvailableSlotsAsync(1, testDate);

            Assert.True(slots.IsSuccess, slots.Message);

            var freeSlot = slots.Data?
                .FirstOrDefault(s => s.IsAvailable);

            Assert.NotNull(freeSlot);

            var testReason = $"OverlapTest-{Guid.NewGuid():N}";
            var email = $"doctor-{Guid.NewGuid():N}@medicare.example";

            var secondUser = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = "Second Test Doctor",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createdUser = await userManager
                .CreateAsync(secondUser);

            Assert.True(createdUser.Succeeded);

            try
            {
                var roleResult = await userManager
                    .AddToRoleAsync(secondUser, "Doctor");

                Assert.True(roleResult.Succeeded);

                // Create Second Doctor
                var secondDoctor = new Doctor
                {
                    UserId = secondUser.Id,
                    SpecializationId = firstDoctor.SpecializationId,
                    ConsultationFee = 300,
                    LicenseNumber = $"T-{Guid.NewGuid():N}",
                    YearsOfExperience = 5,
                    ClinicAddress = "Test Clinic",
                    City = "Alexandria",
                    AppointmentDuration = 30,
                    ApprovalStatus = DoctorApprovalStatus.Approved,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                context.Doctors.Add(secondDoctor);
                await context.SaveChangesAsync();

                // Create Existing Appointment With Second Doctor
                var existingAppointment = new Appointment
                {
                    DoctorId = secondDoctor.DoctorId,
                    PatientId = patient.PatientId,
                    AppointmentDate = testDate,
                    StartTime = freeSlot!.StartTime,
                    EndTime = freeSlot.EndTime,
                    ConsultationFee = 300,
                    Status = AppointmentStatus.Confirmed,
                    Type = AppointmentType.InPerson,
                    Reason = testReason,
                    CreatedAt = DateTime.UtcNow
                };

                context.Appointments.Add(existingAppointment);
                await context.SaveChangesAsync();

                // Try Booking First Doctor At The Same Time
                var dto = new CreateAppointmentDto
                {
                    DoctorId = 1,
                    AppointmentDate = testDate,
                    StartTime = freeSlot.StartTime,
                    Type = AppointmentType.InPerson,
                    Reason = testReason
                };

                var result = await service
                    .CreateAppointmentAsync(dto, patient.UserId);

                // Assert
                Assert.False(result.IsSuccess);

                Assert.Equal(
                    "You already have an appointment at this time.",
                    result.Message);

                Assert.Equal(1, await context.Appointments
                    .CountAsync(a => a.Reason == testReason));
            }
            finally
            {
                // Clean Up Temporary Data
                await context.Appointments
                    .Where(a => a.Reason == testReason)
                    .ExecuteDeleteAsync();

                await context.Doctors
                    .Where(d => d.UserId == secondUser.Id)
                    .ExecuteDeleteAsync();

                context.ChangeTracker.Clear();

                var savedUser = await userManager
                    .FindByIdAsync(secondUser.Id);

                if (savedUser != null)
                {
                    var deleted = await userManager
                        .DeleteAsync(savedUser);

                    Assert.True(deleted.Succeeded);
                }
            }
        }

        [Fact]
        public async Task Appointment_ShouldDenyUnauthorizedDoctor()
        {
            using var provider = TestServices.Build();
            using var scope = provider.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            Assert.Equal("MediCareTestDB",
                context.Database.GetDbConnection().Database);

            var service = scope.ServiceProvider
                .GetRequiredService<IAppointmentService>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var appointment = await context.Appointments
                .AsNoTracking()
                .SingleAsync(a => a.AppointmentId == 1);

            var originalDoctor = await context.Doctors
                .SingleAsync(d =>
                    d.DoctorId == appointment.DoctorId);

            var email = $"doctor-{Guid.NewGuid():N}@medicare.example";

            var otherUser = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = "Unauthorized Test Doctor",
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var created = await userManager.CreateAsync(otherUser);

            Assert.True(created.Succeeded);

            try
            {
                var roleResult = await userManager
                    .AddToRoleAsync(otherUser, "Doctor");

                Assert.True(roleResult.Succeeded);

                var otherDoctor = new Doctor
                {
                    UserId = otherUser.Id,
                    SpecializationId = originalDoctor.SpecializationId,
                    ConsultationFee = 300,
                    LicenseNumber = $"T-{Guid.NewGuid():N}",
                    YearsOfExperience = 5,
                    ClinicAddress = "Test Clinic",
                    City = "Alexandria",
                    AppointmentDuration = 30,
                    ApprovalStatus = DoctorApprovalStatus.Approved,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };

                context.Doctors.Add(otherDoctor);
                await context.SaveChangesAsync();

                // Test Unauthorized Reading
                var readResult = await service
                    .GetAppointmentByIdAsync(
                        appointment.AppointmentId,
                        otherUser.Id);

                Assert.False(readResult.IsSuccess);
                Assert.Null(readResult.Data);

                Assert.Equal(
                    "Appointment not found or access denied.",
                    readResult.Message);

                // Test Unauthorized Status Update
                var updateResult = await service
                    .UpdateAppointmentStatusAsync(
                        new UpdateAppointmentStatusDto
                        {
                            AppointmentId = appointment.AppointmentId,
                            Status = AppointmentStatus.Confirmed
                        },
                        otherUser.Id);

                Assert.False(updateResult.IsSuccess);

                Assert.Equal(
                    "Appointment not found or access denied.",
                    updateResult.Message);

                // Verify Original Appointment
                var saved = await context.Appointments
                    .AsNoTracking()
                    .SingleAsync(a =>
                        a.AppointmentId == appointment.AppointmentId);

                Assert.Equal(appointment.Status, saved.Status);
                Assert.Equal(appointment.UpdatedAt, saved.UpdatedAt);
            }
            finally
            {
                // Clean Up Temporary Doctor
                await context.Doctors
                    .Where(d => d.UserId == otherUser.Id)
                    .ExecuteDeleteAsync();

                context.ChangeTracker.Clear();

                var savedUser = await userManager
                    .FindByIdAsync(otherUser.Id);

                if (savedUser != null)
                {
                    var deleted = await userManager
                        .DeleteAsync(savedUser);

                    Assert.True(deleted.Succeeded);
                }
            }
        }

    }
}
