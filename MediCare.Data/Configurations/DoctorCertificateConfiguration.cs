
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class DoctorCertificateConfiguration
        : IEntityTypeConfiguration<DoctorCertificate>
    {
        public void Configure(
            EntityTypeBuilder<DoctorCertificate> builder)
        {
            // Table Name & Check Constraints
            builder.ToTable("DoctorCertificates", table =>
            {
                table.HasCheckConstraint(
                    "CK_DoctorCertificates_Dates",
                    "[ExpiryDate] IS NULL OR [ExpiryDate] >= [IssueDate]");
            });

            // Primary Key
            builder.HasKey(c => c.CertificateId);

            // Certificate Information
            builder.Property(c => c.CertificateName)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(c => c.IssuingOrganization)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(c => c.FilePath)
                .IsRequired()
                .HasMaxLength(500);

            builder.Property(c => c.IssueDate)
                .HasColumnType("date")
                .IsRequired();

            builder.Property(c => c.ExpiryDate)
                .HasColumnType("date");

            // Verification Information
            builder.Property(c => c.IsVerified)
                .IsRequired();

            builder.Property(c => c.VerifiedAt)
                .HasColumnType("datetime2");

            builder.Property(c => c.UploadedAt)
                .HasColumnType("datetime2")
                .IsRequired();

            // Doctor - Certificates (One-to-Many)
            builder.HasOne(c => c.Doctor)
                .WithMany(d => d.Certificates)
                .HasForeignKey(c => c.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Verifying Admin - Certificates
            builder.HasOne(c => c.VerifiedByUser)
                .WithMany()
                .HasForeignKey(c => c.VerifiedBy)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            // Composite Index
            builder.HasIndex(c => new
            {
                c.DoctorId,
                c.IsVerified
            });
        }
    }
}
