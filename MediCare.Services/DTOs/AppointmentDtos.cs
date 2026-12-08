using System.ComponentModel.DataAnnotations;
using MediCare.Data.Enums;

namespace MediCare.Services.DTOs;

public record TimeSlotDto(TimeOnly StartTime, TimeOnly EndTime);

public class BookAppointmentDto
{
    [Required] public int DoctorId { get; set; }
    [Required] public DateOnly AppointmentDate { get; set; }
    [Required] public TimeOnly StartTime { get; set; }
    public AppointmentType Type { get; set; } = AppointmentType.InPerson;
    [MaxLength(500)] public string? Reason { get; set; }
}

public class RescheduleAppointmentDto
{
    [Required] public DateOnly AppointmentDate { get; set; }
    [Required] public TimeOnly StartTime { get; set; }
}

public class ReasonDto
{
    [MaxLength(500)] public string? Reason { get; set; }
}

public record AppointmentDto(
    int AppointmentId, int DoctorId, string DoctorName, string Specialization,
    int PatientId, string PatientName,
    DateOnly AppointmentDate, TimeOnly StartTime, TimeOnly EndTime, decimal ConsultationFee,
    AppointmentStatus Status, AppointmentType Type, string? Reason, string? CancellationReason,
    DateTime CreatedAt);
