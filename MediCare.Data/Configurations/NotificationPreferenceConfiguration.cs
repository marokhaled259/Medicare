
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class NotificationPreferenceConfiguration
        : IEntityTypeConfiguration<NotificationPreference>
    {
        public void Configure(
            EntityTypeBuilder<NotificationPreference> builder)
        {
            // Table Name
            builder.ToTable("NotificationPreferences");

            // Primary Key
            builder.HasKey(p => p.NotificationPreferenceId);

            // Notification Channels
            builder.Property(p => p.EnableInApp)
                .IsRequired();

            builder.Property(p => p.EnableEmail)
                .IsRequired();

            builder.Property(p => p.EnableSMS)
                .IsRequired();

            // Notification Types
            builder.Property(p => p.EnableAppointmentReminders)
                .IsRequired();

            builder.Property(p => p.EnableAppointmentUpdates)
                .IsRequired();

            builder.Property(p => p.EnableMedicalUpdates)
                .IsRequired();

            builder.Property(p => p.EnableGeneralNotifications)
                .IsRequired();

            // Audit Information
            builder.Property(p => p.CreatedAt)
                .HasColumnType("datetime2")
                .IsRequired();

            builder.Property(p => p.UpdatedAt)
                .HasColumnType("datetime2");

            // User - NotificationPreference (One-to-One)
            builder.HasOne(p => p.User)
                .WithOne(u => u.NotificationPreference)
                .HasForeignKey<NotificationPreference>(
                    p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Unique Index
            builder.HasIndex(p => p.UserId)
                .IsUnique();
        }
    }
}
