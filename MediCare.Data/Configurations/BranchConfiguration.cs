using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class BranchConfiguration : IEntityTypeConfiguration<Branch>
    {
        public void Configure(EntityTypeBuilder<Branch> builder)
        {
            builder.ToTable("Branches");

            builder.HasKey(b => b.BranchId);

            builder.Property(b => b.Name).IsRequired().HasMaxLength(150);
            builder.Property(b => b.Address).IsRequired().HasMaxLength(250);
            builder.Property(b => b.City).IsRequired().HasMaxLength(100);
            builder.Property(b => b.Latitude).IsRequired();
            builder.Property(b => b.Longitude).IsRequired();
            builder.Property(b => b.WorkingDays).IsRequired().HasMaxLength(50);
            builder.Property(b => b.ClosedDays).IsRequired().HasMaxLength(20);
            builder.Property(b => b.PhoneNumber).HasMaxLength(30);
            builder.Property(b => b.IsActive).IsRequired();
            builder.Property(b => b.CreatedAt).HasColumnType("datetime2").IsRequired();
            builder.Property(b => b.UpdatedAt).HasColumnType("datetime2");

            builder.HasIndex(b => b.Name).IsUnique();
            builder.HasIndex(b => new { b.City, b.IsActive });
        }
    }
}