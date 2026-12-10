using MediCare.Data.Repositories;
using MediCare.Services.Security;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace MediCare.Tests;
public class BackendCompletionTests
{
    [Fact]
    public void ReminderMessageUsesEgyptLocalDateAndTime()
    {
        var date = new DateOnly(2026, 12, 15);
        var time = new TimeOnly(10, 30);
        Assert.Equal("You have an appointment on 2026-12-15 at 10:30. Cairo time.", ClinicClock.ReminderMessage(date, time));
        var utc = ClinicClock.AppointmentUtc(date, time);
        Assert.NotNull(utc);
        Assert.Equal(new DateTime(2026, 12, 15, 8, 30, 0, DateTimeKind.Utc), utc.GetValueOrDefault());
    }
    [Fact]
    public async Task SpecificRepositoriesRespectDoctorAvailabilityAndPatientOwnership()
    {
        using var db = TestData.NewDb();
        var s = await TestData.SeedAsync(db);
        var doctor = await db.Doctors.FindAsync(s.DoctorId);
        Assert.NotNull(doctor);
        var spec = await db.Specializations.FindAsync(doctor!.SpecializationId);
        Assert.NotNull(spec);
        doctor.IsActive = true;
        spec!.IsActive = true;
        await db.SaveChangesAsync();
        Assert.Single(await new DoctorRepository(db).Bookable().Where(d => d.DoctorId == s.DoctorId).ToListAsync());
        doctor.IsActive = false;
        await db.SaveChangesAsync();
        Assert.Empty(await new DoctorRepository(db).Bookable().Where(d => d.DoctorId == s.DoctorId).ToListAsync());
        Assert.Single(await new PatientRepository(db).ByUser(s.PatientUserId).ToListAsync());
        Assert.Single(await new MedicalRecordRepository(db).ForPatient(s.PatientId).ToListAsync());
    }
}
