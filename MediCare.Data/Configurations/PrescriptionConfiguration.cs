
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class PrescriptionConfiguration
        : IEntityTypeConfiguration<Prescription>
    {
        public void Configure(
            EntityTypeBuilder<Prescription> builder)
        {
            // Table Name
            builder.ToTable("Prescriptions");

            // Primary Key
            builder.HasKey(p => p.PrescriptionId);

            // Prescription Information
            builder.Property(p => p.Notes)
                .HasMaxLength(2000);

            builder.Property(p => p.IsActive)
                .IsRequired();

            builder.Property(p => p.IssuedAt)
                .HasColumnType("datetime2")
                .IsRequired();

            // Audit Information
            builder.Property(p => p.UpdatedAt)
                .HasColumnType("datetime2");

            // MedicalRecord - Prescriptions
            builder.HasOne(p => p.MedicalRecord)
                .WithMany(m => m.Prescriptions)
                .HasForeignKey(p => p.MedicalRecordId)
                .OnDelete(DeleteBehavior.Restrict);

            // Doctor - Prescriptions
            builder.HasOne(p => p.Doctor)
                .WithMany(d => d.Prescriptions)
                .HasForeignKey(p => p.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Medical Record Index
            builder.HasIndex(p => new
            {
                p.MedicalRecordId,
                p.IsActive
            });

            // Doctor Prescription History Index
            builder.HasIndex(p => new
            {
                p.DoctorId,
                p.IssuedAt
            });
        }
    }
}
