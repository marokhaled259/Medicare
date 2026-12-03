
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class DoctorVacationConfiguration
        : IEntityTypeConfiguration<DoctorVacation>
    {
        public void Configure(
            EntityTypeBuilder<DoctorVacation> builder)
        {
            // Table Name & Check Constraint
            builder.ToTable("DoctorVacations", table =>
            {
                table.HasCheckConstraint(
                    "CK_DoctorVacations_Dates",
                    "[EndDate] >= [StartDate]");
            });

            // Primary Key
            builder.HasKey(v => v.DoctorVacationId);

            // Vacation Information
            builder.Property(v => v.StartDate)
                .HasColumnType("date")
                .IsRequired();

            builder.Property(v => v.EndDate)
                .HasColumnType("date")
                .IsRequired();

            builder.Property(v => v.Reason)
                .HasMaxLength(500);

            builder.Property(v => v.IsActive)
                .IsRequired();

            // Audit Information
            builder.Property(v => v.CreatedAt)
                .HasColumnType("datetime2")
                .IsRequired();

            builder.Property(v => v.UpdatedAt)
                .HasColumnType("datetime2");

            // Doctor - Vacations (One-to-Many)
            builder.HasOne(v => v.Doctor)
                .WithMany(d => d.Vacations)
                .HasForeignKey(v => v.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Composite Index
            builder.HasIndex(v => new
            {
                v.DoctorId,
                v.IsActive,
                v.StartDate,
                v.EndDate
            });
        }
    }
}
