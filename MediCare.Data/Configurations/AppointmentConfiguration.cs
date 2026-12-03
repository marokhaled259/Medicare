
using MediCare.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediCare.Data.Configurations
{
    public class AppointmentConfiguration
        : IEntityTypeConfiguration<Appointment>
    {
        public void Configure(
            EntityTypeBuilder<Appointment> builder)
        {
            // Table Name & Check Constraints
            builder.ToTable("Appointments", table =>
            {
                table.HasCheckConstraint(
                    "CK_Appointments_Time",
                    "[EndTime] > [StartTime]");

                table.HasCheckConstraint(
                    "CK_Appointments_Fee",
                    "[ConsultationFee] >= 0");

                table.HasCheckConstraint(
                    "CK_Appointments_Status",
                    "[Status] BETWEEN 0 AND 6");

                table.HasCheckConstraint(
                    "CK_Appointments_Type",
                    "[Type] IN (0, 1)");
            });

            // Primary Key
            builder.HasKey(a => a.AppointmentId);

            // Appointment Information
            builder.Property(a => a.AppointmentDate)
                .HasColumnType("date")
                .IsRequired();

            builder.Property(a => a.StartTime)
                .HasColumnType("time")
                .IsRequired();

            builder.Property(a => a.EndTime)
                .HasColumnType("time")
                .IsRequired();

            builder.Property(a => a.ConsultationFee)
                .HasPrecision(10, 2)
                .IsRequired();

            builder.Property(a => a.Status)
                .IsRequired();

            builder.Property(a => a.Type)
                .IsRequired();

            builder.Property(a => a.Reason)
                .HasMaxLength(1000);

            builder.Property(a => a.Notes)
                .HasMaxLength(2000);

            // Cancellation Information
            builder.Property(a => a.CancellationReason)
                .HasMaxLength(500);

            builder.Property(a => a.CancelledAt)
                .HasColumnType("datetime2");

            // Audit Information
            builder.Property(a => a.CreatedAt)
                .HasColumnType("datetime2")
                .IsRequired();

            builder.Property(a => a.UpdatedAt)
                .HasColumnType("datetime2");

            // Doctor - Appointments
            builder.HasOne(a => a.Doctor)
                .WithMany(d => d.Appointments)
                .HasForeignKey(a => a.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Patient - Appointments
            builder.HasOne(a => a.Patient)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PatientId)
                .OnDelete(DeleteBehavior.Restrict);

            // Prevent Duplicate Active Booking
            builder.HasIndex(a => new
            {
                a.DoctorId,
                a.AppointmentDate,
                a.StartTime
            })
            .IsUnique()
            .HasFilter("[Status] IN (0, 1, 4)");

            // Doctor Dashboard Index
            builder.HasIndex(a => new
            {
                a.DoctorId,
                a.AppointmentDate,
                a.Status
            });

            // Patient Appointment History Index
            builder.HasIndex(a => new
            {
                a.PatientId,
                a.AppointmentDate,
                a.Status
            });
        }
    }
}
