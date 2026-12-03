
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class SpecializationConfiguration
        : IEntityTypeConfiguration<Specialization>
    {
        public void Configure(
            EntityTypeBuilder<Specialization> builder)
        {
            // Table Name
            builder.ToTable("Specializations");

            // Primary Key
            builder.HasKey(s => s.SpecializationId);

            // Name
            builder.Property(s => s.Name)
                .IsRequired()
                .HasMaxLength(100);

            // Unique Index
            builder.HasIndex(s => s.Name)
                .IsUnique();

            // Description
            builder.Property(s => s.Description)
                .HasMaxLength(500)
                .IsRequired(false);

            // Status
            builder.Property(s => s.IsActive)
                .IsRequired();

            // Audit Information
            builder.Property(s => s.CreatedAt)
                .IsRequired()
                .HasColumnType("datetime2");
        }
    }
}
