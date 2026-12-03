
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class MedicalDocumentConfiguration
        : IEntityTypeConfiguration<MedicalDocument>
    {
        public void Configure(
            EntityTypeBuilder<MedicalDocument> builder)
        {
            // Table Name & Check Constraints
            builder.ToTable("MedicalDocuments", table =>
            {
                table.HasCheckConstraint(
                    "CK_MedicalDocuments_FileSize",
                    "[FileSize] > 0");

                table.HasCheckConstraint(
                    "CK_MedicalDocuments_DocumentType",
                    "[DocumentType] BETWEEN 0 AND 5");
            });

            // Primary Key
            builder.HasKey(d => d.MedicalDocumentId);

            // Document Information
            builder.Property(d => d.Title)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(d => d.Description)
                .HasMaxLength(1000);

            builder.Property(d => d.DocumentType)
                .IsRequired();

            // File Information
            builder.Property(d => d.FileName)
                .IsRequired()
                .HasMaxLength(255);

            builder.Property(d => d.FilePath)
                .IsRequired()
                .HasMaxLength(500);

            builder.Property(d => d.ContentType)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(d => d.FileSize)
                .IsRequired();

            // Audit Information
            builder.Property(d => d.UploadedAt)
                .HasColumnType("datetime2")
                .IsRequired();

            // MedicalRecord - Documents
            builder.HasOne(d => d.MedicalRecord)
                .WithMany(m => m.Documents)
                .HasForeignKey(d => d.MedicalRecordId)
                .OnDelete(DeleteBehavior.Restrict);

            // ApplicationUser - Uploaded Documents
            builder.HasOne(d => d.UploadedByUser)
                .WithMany()
                .HasForeignKey(d => d.UploadedBy)
                .OnDelete(DeleteBehavior.Restrict);

            // Unique File Path
            builder.HasIndex(d => d.FilePath)
                .IsUnique();

            // Composite Index
            builder.HasIndex(d => new
            {
                d.MedicalRecordId,
                d.DocumentType
            });
        }
    }
}
