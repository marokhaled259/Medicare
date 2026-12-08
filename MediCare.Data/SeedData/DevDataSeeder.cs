using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MediCare.Data.SeedData;

/// <summary>
/// Development-only demo data. All accounts share the password <see cref="Password"/>.
/// Safe to run on every start: it does nothing if users already exist.
/// </summary>
public static class DevDataSeeder
{
    public const string Password = "Test@1234";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<MediCareDbContext>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();

        // Use migrations if the project has them, otherwise create the schema directly.
        if (db.Database.GetMigrations().Any()) await db.Database.MigrateAsync();
        else await db.Database.EnsureCreatedAsync();

        foreach (var role in new[] { "Admin", "Doctor", "Patient" })
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));

        if (await users.Users.AnyAsync()) return;

        // ---- Accounts ----
        var admin = await CreateUserAsync(users, "admin@medicare.test", "System Admin", "Admin", "+201000000001");
        var drAhmed = await CreateUserAsync(users, "dr.ahmed@medicare.test", "Dr. Ahmed Hassan", "Doctor", "+201000000002");
        var drSara = await CreateUserAsync(users, "dr.sara@medicare.test", "Dr. Sara Mahmoud", "Doctor", "+201000000003");
        var drKhaled = await CreateUserAsync(users, "dr.khaled@medicare.test", "Dr. Khaled Samir", "Doctor", "+201000000006");
        var mona = await CreateUserAsync(users, "mona@medicare.test", "Mona Ali", "Patient", "+201000000004");
        var omar = await CreateUserAsync(users, "omar@medicare.test", "Omar Khaled", "Patient", "+201000000005");

        // Email/SMS are off for demo users so nothing tries to reach SendGrid/Twilio.
        foreach (var u in new[] { admin, drAhmed, drSara, drKhaled, mona, omar })
            db.NotificationPreferences.Add(new NotificationPreference { UserId = u.Id, EnableEmail = false, EnableSMS = false });

        db.ClinicSettings.Add(new ClinicSetting { ReminderHoursBeforeAppointment = 24 });

        // ---- Doctors & patients ----
        var cardiology = new Specialization { Name = "Cardiology", Description = "Heart and blood vessels" };
        var dermatology = new Specialization { Name = "Dermatology", Description = "Skin, hair and nails" };
        db.Specializations.AddRange(cardiology, dermatology);
        await db.SaveChangesAsync();

        var doctorAhmed = NewDoctor(drAhmed, cardiology, admin, 300m, "EG-LIC-1001", 12);
        var doctorSara = NewDoctor(drSara, dermatology, admin, 250m, "EG-LIC-1002", 8);
        var patientMona = new Patient
        {
            UserId = mona.Id, DateOfBirth = new DateOnly(1990, 5, 14), Gender = "Female",
            City = "Alexandria", BloodType = "A+", Allergies = "Penicillin"
        };
        var patientOmar = new Patient
        {
            UserId = omar.Id, DateOfBirth = new DateOnly(1985, 11, 2), Gender = "Male",
            City = "Alexandria", BloodType = "O+", ChronicDiseases = "Asthma"
        };
        // Dr. Khaled registered himself and is waiting for the admin to approve him.
        var doctorKhaled = NewDoctor(drKhaled, dermatology, admin, 200m, "EG-LIC-1003", 3);
        doctorKhaled.ApprovalStatus = DoctorApprovalStatus.Pending;
        doctorKhaled.RegistrationSource = RegistrationSource.SelfRegistration;
        doctorKhaled.IsActive = false;
        doctorKhaled.ApprovedBy = null;
        doctorKhaled.ApprovedAt = null;
        db.Doctors.AddRange(doctorAhmed, doctorSara, doctorKhaled);
        db.Patients.AddRange(patientMona, patientOmar);
        await db.SaveChangesAsync();

        // Working hours: Sunday to Thursday, 09:00 - 14:00 (so there are slots to book).
        foreach (var doctor in new[] { doctorAhmed, doctorSara })
            foreach (var day in new[] { DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday })
                db.DoctorSchedules.Add(new DoctorSchedule
                {
                    DoctorId = doctor.DoctorId, DayOfWeek = day,
                    StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(14, 0), CreatedAt = DateTime.UtcNow
                });
        await db.SaveChangesAsync();

        // ---- Appointments ----
        var today = DateOnly.FromDateTime(DateTime.Now);
        var soon = DateTime.Now.AddHours(5); // inside the 24h reminder window

        var past1 = NewAppointment(doctorAhmed, patientMona, today.AddDays(-7), new TimeOnly(10, 0), AppointmentStatus.Completed, "Chest pain");
        var past2 = NewAppointment(doctorAhmed, patientOmar, today.AddDays(-3), new TimeOnly(11, 0), AppointmentStatus.Completed, "Routine check-up");
        var inProgress = NewAppointment(doctorAhmed, patientOmar, today, new TimeOnly(9, 0), AppointmentStatus.InProgress, "Shortness of breath");
        var upcoming = NewAppointment(doctorSara, patientMona, DateOnly.FromDateTime(soon),
            new TimeOnly(soon.Hour, soon.Minute), AppointmentStatus.Confirmed, "Skin rash");
        db.Appointments.AddRange(past1, past2, inProgress, upcoming);
        await db.SaveChangesAsync();

        // ---- Medical records, prescriptions ----
        var record1 = new MedicalRecord
        {
            AppointmentId = past1.AppointmentId, Symptoms = "Chest tightness, dizziness",
            Diagnosis = "Mild hypertension", TreatmentNotes = "Low-salt diet, daily walking",
            RequiresFollowUp = true, FollowUpDate = today.AddDays(14)
        };
        var record2 = new MedicalRecord
        {
            AppointmentId = past2.AppointmentId, Symptoms = "None",
            Diagnosis = "Healthy - routine check-up", RequiresFollowUp = false
        };
        db.MedicalRecords.AddRange(record1, record2);
        await db.SaveChangesAsync();

        db.Prescriptions.AddRange(
            new Prescription
            {
                MedicalRecordId = record1.MedicalRecordId, DoctorId = doctorAhmed.DoctorId,
                Notes = "Check blood pressure every morning.",
                Items =
                {
                    new PrescriptionItem { MedicationName = "Amlodipine", Dosage = "5 mg", Frequency = "Once daily", Duration = "30 days", Instructions = "Take in the morning" },
                    new PrescriptionItem { MedicationName = "Aspirin", Dosage = "75 mg", Frequency = "Once daily", Duration = "30 days", Instructions = "After lunch" }
                }
            },
            new Prescription
            {
                MedicalRecordId = record2.MedicalRecordId, DoctorId = doctorAhmed.DoctorId,
                Items = { new PrescriptionItem { MedicationName = "Vitamin D3", Dosage = "1000 IU", Frequency = "Once daily", Duration = "60 days" } }
            });

        db.Notifications.Add(new Notification
        {
            UserId = mona.Id, AppointmentId = past1.AppointmentId, Type = NotificationType.PrescriptionIssued,
            Channel = NotificationChannel.InApp, Status = NotificationStatus.Sent, SentAt = DateTime.UtcNow,
            Title = "New prescription", Message = "Your doctor issued a new prescription."
        });
        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> CreateUserAsync(
        UserManager<ApplicationUser> users, string email, string fullName, string role, string phone)
    {
        var user = new ApplicationUser
        {
            UserName = email, Email = email, EmailConfirmed = true,
            FullName = fullName, PhoneNumber = phone
        };
        var result = await users.CreateAsync(user, Password);
        if (!result.Succeeded)
            throw new InvalidOperationException($"Seeding user {email} failed: " +
                string.Join(", ", result.Errors.Select(e => e.Description)));

        await users.AddToRoleAsync(user, role);
        return user;
    }

    private static Doctor NewDoctor(ApplicationUser user, Specialization spec, ApplicationUser admin,
        decimal fee, string license, int years) => new()
    {
        UserId = user.Id, SpecializationId = spec.SpecializationId, ConsultationFee = fee,
        LicenseNumber = license, YearsOfExperience = years,
        ClinicAddress = "12 Corniche Road", City = "Alexandria",
        ApprovalStatus = DoctorApprovalStatus.Approved, RegistrationSource = RegistrationSource.AdminCreated,
        IsActive = true, ApprovedBy = admin.Id, ApprovedAt = DateTime.UtcNow
    };

    private static Appointment NewAppointment(Doctor doctor, Patient patient, DateOnly date, TimeOnly start,
        AppointmentStatus status, string reason) => new()
    {
        DoctorId = doctor.DoctorId, PatientId = patient.PatientId,
        AppointmentDate = date, StartTime = start, EndTime = start.AddMinutes(30),
        ConsultationFee = doctor.ConsultationFee, Status = status, Reason = reason
    };
}
