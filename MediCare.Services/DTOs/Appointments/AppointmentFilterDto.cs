
using System.ComponentModel.DataAnnotations;
using MediCare.Data.Enums;
using MediCare.Services.DTOs.Common;

namespace MediCare.Services.DTOs.Appointments
{
    public class AppointmentFilterDto : PaginationDto
    {
        [Range(1, int.MaxValue)]
        public int? DoctorId { get; set; }

        [Range(1, int.MaxValue)]
        public int? PatientId { get; set; }

        [EnumDataType(typeof(AppointmentStatus))]
        public AppointmentStatus? Status { get; set; }

        [EnumDataType(typeof(AppointmentType))]
        public AppointmentType? Type { get; set; }

        public DateOnly? FromDate { get; set; }

        public DateOnly? ToDate { get; set; }

        [MaxLength(150)]
        public string? SearchTerm { get; set; }
    }
}
