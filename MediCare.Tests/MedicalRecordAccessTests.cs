using MediCare.Services;
using MediCare.Services.Exceptions;

namespace MediCare.Tests;

public class MedicalRecordAccessTests
{
    private static MedicalRecordService CreateService(MediCare.Data.Context.ApplicationDbContext db) =>
        new(db, files: null!, new FakeNotificationService());

    [Fact]
    public async Task Patient_can_view_own_record()
    {
        using var db = TestData.NewDb();
        var s = await TestData.SeedAsync(db);
        var record = await CreateService(db).GetByIdAsync(1, new UserContext(s.PatientUserId, Roles.Patient));
        Assert.Equal("Test diagnosis", record.Diagnosis);
    }

    [Fact]
    public async Task Another_patient_cannot_view_the_record()
    {
        using var db = TestData.NewDb();
        var s = await TestData.SeedAsync(db);
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateService(db).GetByIdAsync(1, new UserContext(s.OtherPatientUserId, Roles.Patient)));
    }

    [Fact]
    public async Task Treating_doctor_and_admin_can_view_the_record()
    {
        using var db = TestData.NewDb();
        var s = await TestData.SeedAsync(db);
        var service = CreateService(db);
        Assert.NotNull(await service.GetByIdAsync(1, new UserContext(s.DoctorUserId, Roles.Doctor)));
        Assert.NotNull(await service.GetByIdAsync(1, new UserContext("any-admin", Roles.Admin)));
    }

    [Fact]
    public async Task Patient_cannot_update_the_record()
    {
        using var db = TestData.NewDb();
        var s = await TestData.SeedAsync(db);
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            CreateService(db).UpdateAsync(1, new MediCare.Services.DTOs.UpdateMedicalRecordDto { Diagnosis = "Hacked" },
                new UserContext(s.PatientUserId, Roles.Patient)));
    }
}
