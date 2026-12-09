
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class DoctorConfiguration
        : IEntityTypeConfiguration<Doctor>
    {
        public void Configure(EntityTypeBuilder<Doctor> builder)
        {
            // Table Name
            builder.ToTable("Doctors");

            // Primary Key
            builder.HasKey(d => d.DoctorId);

            // Foreign Key
            builder.Property(d => d.UserId)
                .IsRequired();

            // Doctor Information
            builder.Property(d => d.Bio)
                .HasMaxLength(2000);

            builder.Property(d => d.ConsultationFee)
                .HasPrecision(10, 2)
                .IsRequired();

            builder.Property(d => d.ProfileImageUrl)
                .HasMaxLength(500);

            builder.Property(d => d.LicenseNumber)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(d => d.YearsOfExperience)
                .IsRequired();

            builder.Property(d => d.ClinicAddress)
                .IsRequired()
                .HasMaxLength(250);

            builder.Property(d => d.City)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(d => d.AppointmentDuration)
                .IsRequired();

            // Account Approval
            builder.Property(d => d.ApprovalStatus)
                .IsRequired();

            builder.Property(d => d.RegistrationSource)
                .IsRequired();

            builder.Property(d => d.IsActive)
                .IsRequired();
            builder.Property(d => d.IsAvailable)
                .IsRequired()
                .HasDefaultValue(true);

            builder.Property(d => d.RejectionReason)
                .HasMaxLength(500);

            builder.Property(d => d.ApprovedAt)
                .HasColumnType("datetime2");

            // Audit Information
            builder.Property(d => d.CreatedAt)
                .HasColumnType("datetime2")
                .IsRequired();

            builder.Property(d => d.UpdatedAt)
                .HasColumnType("datetime2");

            // Unique Indexes
            builder.HasIndex(d => d.UserId)
                .IsUnique();

            builder.HasIndex(d => d.LicenseNumber)
                .IsUnique();

            // Search Index
            builder.HasIndex(d => new
            {
                d.SpecializationId,
                d.City,
                d.IsActive
            });

            // Doctor - ApplicationUser (One-to-One)
            builder.HasOne(d => d.User)
                .WithOne()
                .HasForeignKey<Doctor>(d => d.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Doctor - Specialization (Many-to-One)
            builder.HasOne(d => d.Specialization)
                .WithMany()
                .HasForeignKey(d => d.SpecializationId)
                .OnDelete(DeleteBehavior.Restrict);

            // Doctor - Approving Admin
            builder.HasOne(d => d.ApprovedByUser)
                .WithMany()
                .HasForeignKey(d => d.ApprovedBy)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
