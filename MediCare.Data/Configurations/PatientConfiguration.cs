
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class PatientConfiguration
        : IEntityTypeConfiguration<Patient>
    {
        public void Configure(
            EntityTypeBuilder<Patient> builder)
        {
            // Table Name
            builder.ToTable("Patients");

            // Primary Key
            builder.HasKey(p => p.PatientId);

            // Foreign Key
            builder.Property(p => p.UserId)
                .IsRequired();

            // Personal Information
            builder.Property(p => p.DateOfBirth)
                .HasColumnType("date")
                .IsRequired();

            builder.Property(p => p.Gender)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(p => p.Address)
                .HasMaxLength(250);

            builder.Property(p => p.City)
                .HasMaxLength(100);

            builder.Property(p => p.ProfileImageUrl)
                .HasMaxLength(500);

            // Medical Information
            builder.Property(p => p.BloodType)
                .HasMaxLength(5);

            builder.Property(p => p.Allergies)
                .HasMaxLength(2000);

            builder.Property(p => p.ChronicDiseases)
                .HasMaxLength(2000);

            builder.Property(p => p.MedicalHistory)
                .HasColumnType("nvarchar(max)");

            // Emergency Contact
            builder.Property(p => p.EmergencyContactName)
                .HasMaxLength(150);

            builder.Property(p => p.EmergencyContactPhone)
                .HasMaxLength(20);

            // Audit Information
            builder.Property(p => p.CreatedAt)
                .HasColumnType("datetime2")
                .IsRequired();

            builder.Property(p => p.UpdatedAt)
                .HasColumnType("datetime2");

            // Unique Index
            builder.HasIndex(p => p.UserId)
                .IsUnique();

            // Patient - ApplicationUser (One-to-One)
            builder.HasOne(p => p.User)
                .WithOne()
                .HasForeignKey<Patient>(p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
