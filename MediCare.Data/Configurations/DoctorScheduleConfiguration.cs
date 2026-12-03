
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class DoctorScheduleConfiguration
        : IEntityTypeConfiguration<DoctorSchedule>
    {
        public void Configure(
            EntityTypeBuilder<DoctorSchedule> builder)
        {
            // Table Name & Check Constraints
            builder.ToTable("DoctorSchedules", table =>
            {
                table.HasCheckConstraint(
                    "CK_DoctorSchedules_Time",
                    "[EndTime] > [StartTime]");

                table.HasCheckConstraint(
                    "CK_DoctorSchedules_DayOfWeek",
                    "[DayOfWeek] BETWEEN 0 AND 6");
            });

            // Primary Key
            builder.HasKey(s => s.DoctorScheduleId);

            // Working Hours
            builder.Property(s => s.DayOfWeek)
                .IsRequired();

            builder.Property(s => s.StartTime)
                .HasColumnType("time")
                .IsRequired();

            builder.Property(s => s.EndTime)
                .HasColumnType("time")
                .IsRequired();

            builder.Property(s => s.IsActive)
                .IsRequired();

            // Audit Information
            builder.Property(s => s.CreatedAt)
                .HasColumnType("datetime2")
                .IsRequired();

            builder.Property(s => s.UpdatedAt)
                .HasColumnType("datetime2");

            // Doctor - Schedules (One-to-Many)
            builder.HasOne(s => s.Doctor)
                .WithMany(d => d.Schedules)
                .HasForeignKey(s => s.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Composite Index
            builder.HasIndex(s => new
            {
                s.DoctorId,
                s.DayOfWeek,
                s.IsActive
            });
        }
    }
}
