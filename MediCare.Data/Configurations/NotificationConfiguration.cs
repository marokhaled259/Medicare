
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class NotificationConfiguration
        : IEntityTypeConfiguration<Notification>
    {
        public void Configure(
            EntityTypeBuilder<Notification> builder)
        {
            // Table Name & Check Constraints
            builder.ToTable("Notifications", table =>
            {
                table.HasCheckConstraint(
                    "CK_Notifications_Type",
                    "[Type] BETWEEN 0 AND 11");

                table.HasCheckConstraint(
                    "CK_Notifications_Channel",
                    "[Channel] BETWEEN 0 AND 2");

                table.HasCheckConstraint(
                    "CK_Notifications_Status",
                    "[Status] BETWEEN 0 AND 2");

                table.HasCheckConstraint(
                    "CK_Notifications_RetryCount",
                    "[RetryCount] >= 0");

                table.HasCheckConstraint(
                    "CK_Notifications_ReadAt",
                    "([IsRead] = 0 AND [ReadAt] IS NULL) OR " +
                    "([IsRead] = 1 AND [ReadAt] IS NOT NULL)");
            });

            // Primary Key
            builder.HasKey(n => n.NotificationId);

            // Notification Information
            builder.Property(n => n.Title)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(n => n.Message)
                .IsRequired()
                .HasMaxLength(2000);

            builder.Property(n => n.Type)
                .IsRequired();

            builder.Property(n => n.Channel)
                .IsRequired();

            builder.Property(n => n.Status)
                .IsRequired();

            // Read Information
            builder.Property(n => n.IsRead)
                .IsRequired();

            builder.Property(n => n.ReadAt)
                .HasColumnType("datetime2");

            // Delivery Information
            builder.Property(n => n.ScheduledAt)
                .HasColumnType("datetime2");

            builder.Property(n => n.SentAt)
                .HasColumnType("datetime2");

            builder.Property(n => n.RetryCount)
                .IsRequired();

            builder.Property(n => n.ErrorMessage)
                .HasMaxLength(2000);

            // Audit Information
            builder.Property(n => n.CreatedAt)
                .HasColumnType("datetime2")
                .IsRequired();

            // User - Notifications
            builder.HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Appointment - Notifications
            builder.HasOne(n => n.Appointment)
                .WithMany(a => a.Notifications)
                .HasForeignKey(n => n.AppointmentId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            // User Notification Center Index
            builder.HasIndex(n => new
            {
                n.UserId,
                n.Channel,
                n.IsRead,
                n.CreatedAt
            });

            // Scheduled Notifications Index
            builder.HasIndex(n => new
            {
                n.Status,
                n.ScheduledAt
            });

            // Appointment Notifications Index
            builder.HasIndex(n => new
            {
                n.AppointmentId,
                n.Type
            });
        }
    }
}
