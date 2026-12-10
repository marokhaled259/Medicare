
using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Services.DTOs.Appointments;

namespace MediCare.Services.Factories
{
    public static class AppointmentFactory
    {
        public static Appointment Create(
            CreateAppointmentDto dto,
            Doctor doctor,
            int patientId)
        {
            if (!dto.AppointmentDate.HasValue ||
                !dto.StartTime.HasValue)
            {
                throw new ArgumentException(
                    "Appointment date and start time are required.");
            }

            if (dto.DoctorId != doctor.DoctorId)
            {
                throw new ArgumentException(
                    "Doctor information does not match.");
            }

            if (doctor.AppointmentDuration <= 0)
            {
                throw new ArgumentException(
                    "Invalid appointment duration.");
            }

            var startTime = dto.StartTime.Value;

            var endTime = startTime.AddMinutes(
                doctor.AppointmentDuration,
                out int wrappedDays);

            if (wrappedDays != 0)
            {
                throw new ArgumentException(
                    "Appointment cannot extend to the next day.");
            }

            return new Appointment
            {
                DoctorId = doctor.DoctorId,
                PatientId = patientId,
                AppointmentDate = dto.AppointmentDate.Value,
                StartTime = startTime,
                EndTime = endTime,
                ConsultationFee = doctor.ConsultationFee,
                Status = AppointmentStatus.Pending,
                Type = dto.Type,
                Reason = dto.Reason?.Trim(),
                CreatedAt = DateTime.UtcNow
            };
        }
    }
}
