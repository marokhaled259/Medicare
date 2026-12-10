
using MediCare.Data.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Data.Context
{
    public class ApplicationDbContext
        : IdentityDbContext<ApplicationUser>
    {
        // Constructor
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Doctor Management
        public DbSet<Doctor> Doctors { get; set; } = null!;

        public DbSet<Specialization> Specializations { get; set; } = null!;

        public DbSet<DoctorCertificate> DoctorCertificates { get; set; } = null!;

        public DbSet<DoctorSchedule> DoctorSchedules { get; set; } = null!;

        public DbSet<DoctorVacation> DoctorVacations { get; set; } = null!;

        // Patient Management
        public DbSet<Patient> Patients { get; set; } = null!;

        // Appointment Management
        public DbSet<Appointment> Appointments { get; set; } = null!;

        // Medical Records
        public DbSet<MedicalRecord> MedicalRecords { get; set; } = null!;

        public DbSet<MedicalDocument> MedicalDocuments { get; set; } = null!;

        // Digital Prescriptions
        public DbSet<Prescription> Prescriptions { get; set; } = null!;

        public DbSet<PrescriptionItem> PrescriptionItems { get; set; } = null!;

        // Notification System
        public DbSet<Notification> Notifications { get; set; } = null!;

        public DbSet<NotificationPreference> NotificationPreferences { get; set; } = null!;

        public DbSet<Branch> Branches { get; set; } = null!;
        public DbSet<BranchSpecialization> BranchSpecializations { get; set; } = null!;

        // System Settings
        public DbSet<ClinicSetting> ClinicSettings { get; set; } = null!;

        protected override void OnModelCreating(
            ModelBuilder builder)
        {
            // Apply ASP.NET Core Identity Configuration
            base.OnModelCreating(builder);

            // Apply All Fluent API Configurations
            builder.ApplyConfigurationsFromAssembly(
                typeof(ApplicationDbContext).Assembly);
        }
    }
}
