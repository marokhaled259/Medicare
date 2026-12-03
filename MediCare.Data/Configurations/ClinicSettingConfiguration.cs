
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class ClinicSettingConfiguration
        : IEntityTypeConfiguration<ClinicSetting>
    {
        public void Configure(
            EntityTypeBuilder<ClinicSetting> builder)
        {
            // Table Name & Check Constraints
            builder.ToTable("ClinicSettings", table =>
            {
                table.HasCheckConstraint(
                    "CK_ClinicSettings_SingleRecord",
                    "[ClinicSettingId] = 1");

                table.HasCheckConstraint(
                    "CK_ClinicSettings_MaxBookingDays",
                    "[MaxBookingDaysInAdvance] > 0");

                table.HasCheckConstraint(
                    "CK_ClinicSettings_CancellationDeadline",
                    "[CancellationDeadlineHours] >= 0");

                table.HasCheckConstraint(
                    "CK_ClinicSettings_RescheduleDeadline",
                    "[RescheduleDeadlineHours] >= 0");

                table.HasCheckConstraint(
                    "CK_ClinicSettings_ReminderHours",
                    "[ReminderHoursBeforeAppointment] >= 0");
            });

            // Primary Key
            builder.HasKey(s => s.ClinicSettingId);

            builder.Property(s => s.ClinicSettingId)
                .ValueGeneratedNever();

            // Clinic Information
            builder.Property(s => s.ClinicName)
                .IsRequired()
                .HasMaxLength(150);

            builder.Property(s => s.Email)
                .HasMaxLength(256);

            builder.Property(s => s.PhoneNumber)
                .HasMaxLength(20);

            builder.Property(s => s.Address)
                .HasMaxLength(500);

            builder.Property(s => s.LogoUrl)
                .HasMaxLength(500);

            builder.Property(s => s.Currency)
                .IsRequired()
                .HasMaxLength(3);

            // Booking Settings
            builder.Property(s => s.MaxBookingDaysInAdvance)
                .IsRequired();

            builder.Property(s => s.CancellationDeadlineHours)
                .IsRequired();

            builder.Property(s => s.RescheduleDeadlineHours)
                .IsRequired();

            builder.Property(s => s.ReminderHoursBeforeAppointment)
                .IsRequired();

            // System Settings
            builder.Property(s => s.AllowOnlineAppointments)
                .IsRequired();

            builder.Property(s => s.AllowPatientCancellation)
                .IsRequired();

            builder.Property(s => s.AllowPatientRescheduling)
                .IsRequired();

            builder.Property(s => s.MaintenanceMode)
                .IsRequired();

            // Audit Information
            builder.Property(s => s.CreatedAt)
                .HasColumnType("datetime2")
                .IsRequired();

            builder.Property(s => s.UpdatedAt)
                .HasColumnType("datetime2");

            // Updated By User Relationship
            builder.HasOne(s => s.UpdatedByUser)
                .WithMany()
                .HasForeignKey(s => s.UpdatedBy)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
