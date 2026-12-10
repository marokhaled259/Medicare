using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Tests;

public record Scenario(
    int DoctorId, int PatientId, int AppointmentId,
    string DoctorUserId, string PatientUserId, string OtherPatientUserId);

/// <summary>Records every notification instead of sending it.</summary>
public class FakeNotificationService : INotificationService
{
    public List<(string UserId, NotificationType Type)> Sent { get; } = new();

    public Task SendAsync(string userId, NotificationType type, string title, string message, int? appointmentId = null)
    {
        Sent.Add((userId, type));
        return Task.CompletedTask;
    }

    public Task<List<MediCare.Services.DTOs.NotificationDto>> GetMyNotificationsAsync(string userId, bool unreadOnly, int page, int pageSize) => throw new NotImplementedException();
    public Task<int> GetUnreadCountAsync(string userId) => throw new NotImplementedException();
    public Task MarkAsReadAsync(int notificationId, string userId) => throw new NotImplementedException();
    public Task<int> MarkAllAsReadAsync(string userId) => throw new NotImplementedException();
    public Task<int> RetryFailedAsync(CancellationToken ct = default) => throw new NotImplementedException();
}

public static class TestData
{
    public static ApplicationDbContext NewDb() =>
    new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    /// <summary>One approved doctor, two patients, and one completed appointment with a medical record.</summary>
    public static async Task<Scenario> SeedAsync(ApplicationDbContext db)
    {
        var doctorUser = new ApplicationUser { Id = "doc-user", UserName = "doc@test", Email = "doc@test", FullName = "Dr Test" };
        var patientUser = new ApplicationUser { Id = "pat-user", UserName = "pat@test", Email = "pat@test", FullName = "Patient One" };
        var otherUser = new ApplicationUser { Id = "pat2-user", UserName = "pat2@test", Email = "pat2@test", FullName = "Patient Two" };
        var spec = new Specialization { Name = "Cardiology" };
        db.Users.AddRange(doctorUser, patientUser, otherUser);
        db.Specializations.Add(spec);
        await db.SaveChangesAsync();

        var doctor = new Doctor
        {
            UserId = doctorUser.Id, SpecializationId = spec.SpecializationId, LicenseNumber = "L1",
            ClinicAddress = "x", City = "Alexandria", ApprovalStatus = DoctorApprovalStatus.Approved,
            IsActive = true, ConsultationFee = 100, AppointmentDuration = 30
        };
        var patient = new Patient { UserId = patientUser.Id, Gender = "Female", DateOfBirth = new DateOnly(1990, 1, 1) };
        var other = new Patient { UserId = otherUser.Id, Gender = "Male", DateOfBirth = new DateOnly(1991, 1, 1) };
        db.Doctors.Add(doctor);
        db.Patients.AddRange(patient, other);
        await db.SaveChangesAsync();

        var appointment = new Appointment
        {
            DoctorId = doctor.DoctorId, PatientId = patient.PatientId,
            AppointmentDate = DateOnly.FromDateTime(DateTime.Now).AddDays(-1),
            StartTime = new TimeOnly(10, 0), EndTime = new TimeOnly(10, 30),
            Status = AppointmentStatus.Completed
        };
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();

        db.MedicalRecords.Add(new MedicalRecord { AppointmentId = appointment.AppointmentId, Diagnosis = "Test diagnosis" });
        await db.SaveChangesAsync();

        return new Scenario(doctor.DoctorId, patient.PatientId, appointment.AppointmentId,
            doctorUser.Id, patientUser.Id, otherUser.Id);
    }
}
