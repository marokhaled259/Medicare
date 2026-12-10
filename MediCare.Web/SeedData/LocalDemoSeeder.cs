using MediCare.Data.Context;
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.SeedData;

public static class LocalDemoSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db, UserManager<ApplicationUser> users, string password)
    {
        var connection = new SqlConnectionStringBuilder(db.Database.GetConnectionString());
        var server = connection.DataSource.Split('\\', ',')[0];
        if (!new[] { "localhost", ".", "(local)", "(localdb)", "127.0.0.1" }.Contains(server, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Demo seed requires a local SQL Server.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var demoAdmin = await CreateUser("admin@medicare-demo.test", "Demo Administrator", "Admin");
        var patientUser = await CreateUser("patient@medicare-demo.test", "Demo Patient", "Patient");
        var patient = await db.Patients.SingleOrDefaultAsync(p => p.UserId == patientUser.Id);
        if (patient == null)
        {
            patient = new Patient { UserId = patientUser.Id, DateOfBirth = new DateOnly(1995, 1, 1), Gender = "Male", City = "Alexandria" };
            db.Patients.Add(patient);
        }
        var definitions = new[] { ("General Medicine", "Demo Dr. Alex Morgan", 250m), ("Cardiology", "Demo Dr. Sam Taylor", 350m), ("Dentistry", "Demo Dr. Jamie Reed", 300m), ("Dermatology", "Demo Dr. Robin Lee", 280m), ("Pediatrics", "Demo Dr. Casey Lane", 270m), ("Neurology", "Demo Dr. Jordan Kim", 400m) };
        var doctors = new List<Doctor>();
        for (var i = 0; i < definitions.Length; i++)
        {
            var (specialty, name, fee) = definitions[i];
            var spec = await db.Specializations.FirstAsync(x => x.Name == specialty);
            var user = await CreateUser($"doctor{i + 1}@medicare-demo.test", name, "Doctor");
            var doctor = await db.Doctors.SingleOrDefaultAsync(x => x.UserId == user.Id);
            if (doctor == null)
            {
                doctor = new Doctor
                {
                    UserId = user.Id, SpecializationId = spec.SpecializationId, LicenseNumber = $"DEMO-LOCAL-{i + 1:000}", 
                    Bio = "Fictional demonstration profile for software testing only.", ConsultationFee = fee, YearsOfExperience = 5 + i,
                    ClinicAddress = "Illustrative demo location — not a real clinic", City = "Alexandria", AppointmentDuration = 30,
                    ApprovalStatus = DoctorApprovalStatus.Approved, IsActive = true, IsAvailable = true,
                    ApprovedBy = demoAdmin.Id, ApprovedAt = DateTime.UtcNow, RegistrationSource = RegistrationSource.AdminCreated
                };
                foreach (var day in Enum.GetValues<DayOfWeek>())
                    doctor.Schedules.Add(new DoctorSchedule { DayOfWeek = day, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(17, 0), IsActive = true });
                db.Doctors.Add(doctor);
            }
            doctors.Add(doctor);
        }
        await db.SaveChangesAsync();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo")));
        if (!await db.Appointments.AnyAsync(a => a.PatientId == patient.PatientId))
        {
            for (var i = 0; i < doctors.Count; i++)
            {
                var d = doctors[i];
                db.Appointments.Add(new Appointment { DoctorId = d.DoctorId, PatientId = patient.PatientId,
                    AppointmentDate = today.AddDays(-7-i), StartTime = new TimeOnly(10,0), EndTime = new TimeOnly(10,30),
                    ConsultationFee = d.ConsultationFee, Status = AppointmentStatus.Completed, Reason = "Synthetic demo visit", Type = AppointmentType.InPerson });
            }
        }
        if (!await db.Branches.AnyAsync(b => b.Name == "Demo - Alexandria"))
        {
            var specs = await db.Specializations.Where(x => x.IsActive).Take(4).ToListAsync();
            var b = new Branch { Name = "Demo - Alexandria", City = "Alexandria", Address = "Illustrative map point only — not a healthcare facility",
                Latitude = 31.20, Longitude = 29.92, OpeningTime = new TimeOnly(9,0), ClosingTime = new TimeOnly(17,0), WorkingDays = "Daily", ClosedDays = "", IsActive = true };
            foreach(var spec in specs) b.BranchSpecializations.Add(new BranchSpecialization { SpecializationId = spec.SpecializationId });
            db.Branches.Add(b);
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        async Task<ApplicationUser> CreateUser(string email, string name, string role)
        {
            var u = await users.FindByEmailAsync(email);
            if (u != null)
            {
                if (!await users.IsInRoleAsync(u, role) || !u.FullName.StartsWith("Demo ", StringComparison.Ordinal))
                    throw new InvalidOperationException("Reserved demo email already exists.");
                return u;
            }
            u = new ApplicationUser { UserName = email, Email = email, FullName = name, EmailConfirmed = true, IsActive = true,
                NotificationPreference = new NotificationPreference { EnableEmail = false, EnableSMS = false, EnableInApp = true } };
            Check(await users.CreateAsync(u, password));
            Check(await users.AddToRoleAsync(u, role));
            return u;
        }
        static void Check(IdentityResult r) { if (!r.Succeeded) throw new InvalidOperationException(string.Join("; ", r.Errors.Select(e => e.Description))); }
    }
}