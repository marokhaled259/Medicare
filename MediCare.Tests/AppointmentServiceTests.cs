using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services.DTOs.Appointments;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using CoreAppointmentService = MediCare.Services.Interfaces.IAppointmentService;

namespace MediCare.Tests;

[CollectionDefinition("Integrated appointment notifications", DisableParallelization = true)]
public class IntegratedAppointmentNotificationCollection { }

[Collection("Integrated appointment notifications")]
public class AppointmentServiceTests : IAsyncLifetime
{
    private readonly ServiceProvider _provider = TestServices.Build();
    private readonly string _doctorUserId = Guid.NewGuid().ToString();
    private readonly string _patientUserId = Guid.NewGuid().ToString();
    private readonly string _otherPatientUserId = Guid.NewGuid().ToString();
    private int _doctorId;
    private int _patientId;
    private int _otherPatientId;
    private DateOnly _tomorrow;
    private bool _seeded;

    private static void CheckDatabase(ApplicationDbContext db)
    {
        Assert.True(db.Database.IsSqlServer());
        Assert.True(string.Equals(db.Database.GetDbConnection().Database,
            "MediCareTestDB", StringComparison.OrdinalIgnoreCase),
            "These tests must only use MediCareTestDB.");
    }

    public async Task InitializeAsync()
    {
        await using var scope = _provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        CheckDatabase(db);

        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows() ? "Egypt Standard Time" : "Africa/Cairo");
        _tomorrow = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, timeZone)).AddDays(1);

        var settings = await db.ClinicSettings.AsNoTracking()
            .SingleOrDefaultAsync(s => s.ClinicSettingId == 1);
        Assert.True(settings != null && !settings.MaintenanceMode &&
            settings.MaxBookingDaysInAdvance >= 1,
            "MediCareTestDB needs clinic settings with booking enabled.");

        var specialization = await db.Specializations.AsNoTracking()
            .FirstOrDefaultAsync(s => s.IsActive);
        Assert.NotNull(specialization);

        await using var transaction = await db.Database.BeginTransactionAsync();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await CreateUserAsync(users, _doctorUserId, "Test Doctor", "Doctor");
        await CreateUserAsync(users, _patientUserId, "Test Patient", "Patient");
        await CreateUserAsync(users, _otherPatientUserId, "Other Test Patient", "Patient");

        var doctor = new Doctor
        {
            UserId = _doctorUserId,
            SpecializationId = specialization!.SpecializationId,
            LicenseNumber = "TEST-" + Guid.NewGuid().ToString("N"),
            ClinicAddress = "Test clinic",
            City = "Alexandria",
            ApprovalStatus = DoctorApprovalStatus.Approved,
            IsActive = true,
            ConsultationFee = 100,
            AppointmentDuration = 30
        };
        var patient = new Patient
        {
            UserId = _patientUserId,
            Gender = "Female",
            DateOfBirth = new DateOnly(1990, 1, 1)
        };
        var otherPatient = new Patient
        {
            UserId = _otherPatientUserId,
            Gender = "Male",
            DateOfBirth = new DateOnly(1991, 1, 1)
        };
        db.Doctors.Add(doctor);
        db.Patients.AddRange(patient, otherPatient);
        await db.SaveChangesAsync();
        _doctorId = doctor.DoctorId;
        _patientId = patient.PatientId;
        _otherPatientId = otherPatient.PatientId;

        db.DoctorSchedules.Add(new DoctorSchedule
        {
            DoctorId = _doctorId,
            DayOfWeek = _tomorrow.DayOfWeek,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(11, 0),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        _seeded = true;
    }

    private static async Task CreateUserAsync(UserManager<ApplicationUser> users,
        string id, string name, string role)
    {
        var email = $"test-{id}@medicare.example";
        var user = new ApplicationUser
        {
            Id = id,
            UserName = email,
            Email = email,
            FullName = name,
            IsActive = true,
            EmailConfirmed = true
        };
        var created = await users.CreateAsync(user);
        Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(e => e.Description)));
        var assigned = await users.AddToRoleAsync(user, role);
        Assert.True(assigned.Succeeded, string.Join("; ", assigned.Errors.Select(e => e.Description)));
    }

    private CreateAppointmentDto Booking(int minute = 0) => new()
    {
        DoctorId = _doctorId,
        AppointmentDate = _tomorrow,
        StartTime = new TimeOnly(9, minute),
        Type = AppointmentType.InPerson,
        Reason = "Automated integration test"
    };

    [Fact]
    public async Task Slots_follow_the_doctor_schedule()
    {
        await using var scope = _provider.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<CoreAppointmentService>();
        var result = await service.GetAvailableSlotsAsync(_doctorId, _tomorrow);
        Assert.True(result.IsSuccess, result.Message);
        Assert.NotNull(result.Data);
        var slots = result.Data!.Where(s => s.IsAvailable).ToList();
        Assert.Equal(4, slots.Count);
        Assert.Equal(new TimeOnly(9, 0), slots[0].StartTime);
    }

    [Fact]
    public async Task Vacation_removes_all_slots()
    {
        await using (var setup = _provider.CreateAsyncScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            CheckDatabase(db);
            db.DoctorVacations.Add(new DoctorVacation
            {
                DoctorId = _doctorId,
                StartDate = _tomorrow,
                EndDate = _tomorrow,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
        await using var scope = _provider.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<CoreAppointmentService>();
        var result = await service.GetAvailableSlotsAsync(_doctorId, _tomorrow);
        Assert.True(result.IsSuccess, result.Message);
        Assert.NotNull(result.Data);
        Assert.Empty(result.Data!);
    }

    [Fact]
    public async Task Booking_creates_pending_appointment_and_notifies_the_doctor()
    {
        await using var scope = _provider.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<CoreAppointmentService>();
        var notifications = scope.ServiceProvider.GetRequiredService<FakeNotificationService>();
        var result = await service.CreateAppointmentAsync(Booking(), _patientUserId);
        Assert.True(result.IsSuccess, result.Message);
        Assert.NotNull(result.Data);
        Assert.Equal(AppointmentStatus.Pending, result.Data!.Status);
        Assert.Single(notifications.Sent, n => n.UserId == _doctorUserId &&
            n.Type == NotificationType.AppointmentBooked);
    }

    [Fact]
    public async Task The_same_slot_cannot_be_booked_twice()
    {
        await using (var firstScope = _provider.CreateAsyncScope())
        {
            var service = firstScope.ServiceProvider.GetRequiredService<CoreAppointmentService>();
            var result = await service.CreateAppointmentAsync(Booking(), _patientUserId);
            Assert.True(result.IsSuccess, result.Message);
        }
        await using var secondScope = _provider.CreateAsyncScope();
        var secondService = secondScope.ServiceProvider.GetRequiredService<CoreAppointmentService>();
        var second = await secondService.CreateAppointmentAsync(Booking(), _otherPatientUserId);
        Assert.False(second.IsSuccess);
        var notifications = secondScope.ServiceProvider.GetRequiredService<FakeNotificationService>();
        Assert.Empty(notifications.Sent);
        var db = secondScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(1, await db.Appointments.CountAsync(a => a.DoctorId == _doctorId &&
            a.AppointmentDate == _tomorrow && a.StartTime == new TimeOnly(9, 0)));
    }

    [Fact]
    public async Task Only_the_appointments_doctor_can_confirm()
    {
        int appointmentId;
        await using (var bookingScope = _provider.CreateAsyncScope())
        {
            var service = bookingScope.ServiceProvider.GetRequiredService<CoreAppointmentService>();
            var booked = await service.CreateAppointmentAsync(Booking(30), _patientUserId);
            Assert.True(booked.IsSuccess, booked.Message);
            Assert.NotNull(booked.Data);
            appointmentId = booked.Data!.AppointmentId;
        }
        var dto = new UpdateAppointmentStatusDto
        {
            AppointmentId = appointmentId,
            Status = AppointmentStatus.Confirmed
        };
        await using (var patientScope = _provider.CreateAsyncScope())
        {
            var service = patientScope.ServiceProvider.GetRequiredService<CoreAppointmentService>();
            var denied = await service.UpdateAppointmentStatusAsync(dto, _patientUserId);
            Assert.False(denied.IsSuccess);
            Assert.Empty(patientScope.ServiceProvider.GetRequiredService<FakeNotificationService>().Sent);
        }
        await using var doctorScope = _provider.CreateAsyncScope();
        var doctorService = doctorScope.ServiceProvider.GetRequiredService<CoreAppointmentService>();
        var confirmed = await doctorService.UpdateAppointmentStatusAsync(dto, _doctorUserId);
        Assert.True(confirmed.IsSuccess, confirmed.Message);
        Assert.NotNull(confirmed.Data);
        Assert.Equal(AppointmentStatus.Confirmed, confirmed.Data!.Status);
        var notifications = doctorScope.ServiceProvider.GetRequiredService<FakeNotificationService>();
        Assert.Single(notifications.Sent, n => n.UserId == _patientUserId &&
            n.Type == NotificationType.AppointmentConfirmed);
    }

    public async Task DisposeAsync()
    {
        try
        {
            if (!_seeded) return;
            await using var scope = _provider.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            CheckDatabase(db);
            await using var transaction = await db.Database.BeginTransactionAsync();
            // Only remove data created by this test, never other fixtures or the clinic settings.
            db.Appointments.RemoveRange(await db.Appointments.Where(a => a.DoctorId == _doctorId &&
                (a.PatientId == _patientId || a.PatientId == _otherPatientId)).ToListAsync());
            db.DoctorSchedules.RemoveRange(await db.DoctorSchedules.Where(s => s.DoctorId == _doctorId).ToListAsync());
            db.DoctorVacations.RemoveRange(await db.DoctorVacations.Where(v => v.DoctorId == _doctorId).ToListAsync());
            await db.SaveChangesAsync();
            db.Doctors.RemoveRange(await db.Doctors.Where(d => d.DoctorId == _doctorId &&
                d.UserId == _doctorUserId).ToListAsync());
            db.Patients.RemoveRange(await db.Patients.Where(p =>
                (p.PatientId == _patientId && p.UserId == _patientUserId) ||
                (p.PatientId == _otherPatientId && p.UserId == _otherPatientUserId)).ToListAsync());
            await db.SaveChangesAsync();
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            foreach (var id in new[] { _doctorUserId, _patientUserId, _otherPatientUserId })
            {
                var user = await users.FindByIdAsync(id);
                if (user == null) continue;
                var deleted = await users.DeleteAsync(user);
                Assert.True(deleted.Succeeded, string.Join("; ", deleted.Errors.Select(e => e.Description)));
            }
            await transaction.CommitAsync();
        }
        finally
        {
            await _provider.DisposeAsync();
        }
    }
}
