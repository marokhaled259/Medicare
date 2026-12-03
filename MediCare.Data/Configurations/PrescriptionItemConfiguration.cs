
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class PrescriptionItemConfiguration
        : IEntityTypeConfiguration<PrescriptionItem>
    {
        public void Configure(
            EntityTypeBuilder<PrescriptionItem> builder)
        {
            // Table Name
            builder.ToTable("PrescriptionItems");

            // Primary Key
            builder.HasKey(p => p.PrescriptionItemId);

            // Medication Information
            builder.Property(p => p.MedicationName)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(p => p.Dosage)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(p => p.Frequency)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(p => p.Duration)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(p => p.Instructions)
                .HasMaxLength(1000);

            // Audit Information
            builder.Property(p => p.CreatedAt)
                .HasColumnType("datetime2")
                .IsRequired();

            builder.Property(p => p.UpdatedAt)
                .HasColumnType("datetime2");

            // Prescription - Items (One-to-Many)
            builder.HasOne(p => p.Prescription)
                .WithMany(p => p.Items)
                .HasForeignKey(p => p.PrescriptionId)
                .OnDelete(DeleteBehavior.Restrict);

            // Prescription Index
            builder.HasIndex(p => p.PrescriptionId);
        }
    }
}
