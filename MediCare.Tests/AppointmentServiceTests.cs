using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services;
using MediCare.Services.DTOs;
using MediCare.Services.Exceptions;

namespace MediCare.Tests;

public class AppointmentServiceTests
{
    private static DateOnly Tomorrow => DateOnly.FromDateTime(DateTime.Now).AddDays(1);

    private static async Task AddScheduleAsync(MediCare.Data.Context.MediCareDbContext db, int doctorId)
    {
        db.DoctorSchedules.Add(new DoctorSchedule
        {
            DoctorId = doctorId, DayOfWeek = Tomorrow.DayOfWeek,
            StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(11, 0), CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Slots_follow_the_doctor_schedule()
    {
        using var db = TestData.NewDb();
        var s = await TestData.SeedAsync(db);
        await AddScheduleAsync(db, s.DoctorId);

        var slots = await new AppointmentService(db, new FakeNotificationService())
            .GetAvailableSlotsAsync(s.DoctorId, Tomorrow);

        Assert.Equal(4, slots.Count); // 09:00-11:00 with 30 minute slots
        Assert.Equal(new TimeOnly(9, 0), slots[0].StartTime);
    }

    [Fact]
    public async Task Vacation_removes_all_slots()
    {
        using var db = TestData.NewDb();
        var s = await TestData.SeedAsync(db);
        await AddScheduleAsync(db, s.DoctorId);
        db.DoctorVacations.Add(new DoctorVacation
        {
            DoctorId = s.DoctorId, StartDate = Tomorrow, EndDate = Tomorrow, CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var slots = await new AppointmentService(db, new FakeNotificationService())
            .GetAvailableSlotsAsync(s.DoctorId, Tomorrow);

        Assert.Empty(slots);
    }

    [Fact]
    public async Task Booking_creates_pending_appointment_and_notifies_the_doctor()
    {
        using var db = TestData.NewDb();
        var s = await TestData.SeedAsync(db);
        await AddScheduleAsync(db, s.DoctorId);
        var notifications = new FakeNotificationService();
        var service = new AppointmentService(db, notifications);

        var result = await service.BookAsync(
            new BookAppointmentDto { DoctorId = s.DoctorId, AppointmentDate = Tomorrow, StartTime = new TimeOnly(9, 0) },
            new UserContext(s.PatientUserId, Roles.Patient));

        Assert.Equal(AppointmentStatus.Pending, result.Status);
        Assert.Contains(notifications.Sent, n => n.UserId == s.DoctorUserId && n.Type == NotificationType.AppointmentBooked);
    }

    [Fact]
    public async Task The_same_slot_cannot_be_booked_twice()
    {
        using var db = TestData.NewDb();
        var s = await TestData.SeedAsync(db);
        await AddScheduleAsync(db, s.DoctorId);
        var service = new AppointmentService(db, new FakeNotificationService());
        var dto = new BookAppointmentDto { DoctorId = s.DoctorId, AppointmentDate = Tomorrow, StartTime = new TimeOnly(9, 0) };

        await service.BookAsync(dto, new UserContext(s.PatientUserId, Roles.Patient));

        await Assert.ThrowsAsync<BadRequestException>(() =>
            service.BookAsync(dto, new UserContext(s.OtherPatientUserId, Roles.Patient)));
    }

    [Fact]
    public async Task Only_the_appointments_doctor_can_confirm()
    {
        using var db = TestData.NewDb();
        var s = await TestData.SeedAsync(db);
        await AddScheduleAsync(db, s.DoctorId);
        var service = new AppointmentService(db, new FakeNotificationService());
        var booked = await service.BookAsync(
            new BookAppointmentDto { DoctorId = s.DoctorId, AppointmentDate = Tomorrow, StartTime = new TimeOnly(9, 30) },
            new UserContext(s.PatientUserId, Roles.Patient));

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.ConfirmAsync(booked.AppointmentId, new UserContext(s.PatientUserId, Roles.Patient)));

        var confirmed = await service.ConfirmAsync(booked.AppointmentId, new UserContext(s.DoctorUserId, Roles.Doctor));
        Assert.Equal(AppointmentStatus.Confirmed, confirmed.Status);
    }
}
