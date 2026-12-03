
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class MedicalRecordConfiguration
        : IEntityTypeConfiguration<MedicalRecord>
    {
        public void Configure(
            EntityTypeBuilder<MedicalRecord> builder)
        {
            // Table Name & Check Constraint
            builder.ToTable("MedicalRecords", table =>
            {
                table.HasCheckConstraint(
                    "CK_MedicalRecords_FollowUp",
                    "([RequiresFollowUp] = 0 AND [FollowUpDate] IS NULL) OR " +
                    "([RequiresFollowUp] = 1 AND [FollowUpDate] IS NOT NULL)");
            });

            // Primary Key
            builder.HasKey(m => m.MedicalRecordId);

            // Medical Information
            builder.Property(m => m.Symptoms)
                .HasMaxLength(2000);

            builder.Property(m => m.Diagnosis)
                .IsRequired()
                .HasMaxLength(3000);

            builder.Property(m => m.TreatmentNotes)
                .HasMaxLength(4000);

            builder.Property(m => m.Notes)
                .HasMaxLength(2000);

            // Follow-up Information
            builder.Property(m => m.RequiresFollowUp)
                .IsRequired();

            builder.Property(m => m.FollowUpDate)
                .HasColumnType("date");

            // Audit Information
            builder.Property(m => m.CreatedAt)
                .HasColumnType("datetime2")
                .IsRequired();

            builder.Property(m => m.UpdatedAt)
                .HasColumnType("datetime2");

            // Appointment - MedicalRecord (One-to-One)
            builder.HasOne(m => m.Appointment)
                .WithOne(a => a.MedicalRecord)
                .HasForeignKey<MedicalRecord>(
                    m => m.AppointmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Unique Index
            builder.HasIndex(m => m.AppointmentId)
                .IsUnique();
        }
    }
}
