
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class ApplicationUserConfiguration
        : IEntityTypeConfiguration<ApplicationUser>
    {
        public void Configure(
            EntityTypeBuilder<ApplicationUser> builder)
        {
            // Full Name
            builder.Property(u => u.FullName)
                .IsRequired()
                .HasMaxLength(150);

            // Account Status
            builder.Property(u => u.IsActive)
                .IsRequired();

            // Audit Information
            builder.Property(u => u.CreatedAt)
                .IsRequired()
                .HasColumnType("datetime2");

            builder.Property(u => u.UpdatedAt)
                .IsRequired(false)
                .HasColumnType("datetime2");
        }
    }
}
