using MediCare.Data.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Context;

public class MediCareDbContext : IdentityDbContext<ApplicationUser>
{
    public MediCareDbContext(DbContextOptions<MediCareDbContext> options) : base(options) { }

    public DbSet<Specialization> Specializations => Set<Specialization>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<DoctorSchedule> DoctorSchedules => Set<DoctorSchedule>();
    public DbSet<DoctorVacation> DoctorVacations => Set<DoctorVacation>();
    public DbSet<DoctorCertificate> DoctorCertificates => Set<DoctorCertificate>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ClinicSetting> ClinicSettings => Set<ClinicSetting>();
    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();
    public DbSet<MedicalDocument> MedicalDocuments => Set<MedicalDocument>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Entities with two relationships to ApplicationUser need explicit FKs.
        builder.Entity<Doctor>().HasOne(d => d.User).WithMany().HasForeignKey(d => d.UserId);
        builder.Entity<Doctor>().HasOne(d => d.ApprovedByUser).WithMany().HasForeignKey(d => d.ApprovedBy);
        builder.Entity<MedicalDocument>().HasOne(m => m.UploadedByUser).WithMany().HasForeignKey(m => m.UploadedBy);
        builder.Entity<DoctorCertificate>().HasOne(c => c.VerifiedByUser).WithMany().HasForeignKey(c => c.VerifiedBy);
        builder.Entity<ClinicSetting>().HasOne(c => c.UpdatedByUser).WithMany().HasForeignKey(c => c.UpdatedBy);

        // Double-booking protection: one ACTIVE appointment (Pending=0, Confirmed=1, InProgress=4)
        // per doctor, date and start time. Cancelled/Rejected/Completed/NoShow rows don't block the slot.
        builder.Entity<Appointment>()
            .HasIndex(a => new { a.DoctorId, a.AppointmentDate, a.StartTime })
            .IsUnique()
            .HasFilter("[Status] IN (0, 1, 4)");

        // Avoid SQL Server "multiple cascade paths" errors (only for our own entities).
        var ns = typeof(Doctor).Namespace;
        foreach (var fk in builder.Model.GetEntityTypes()
                     .Where(e => e.ClrType.Namespace == ns)
                     .SelectMany(e => e.GetForeignKeys()))
        {
            fk.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }
}
