
namespace MediCare.Services.DTOs.Reports
{
    public class DoctorRevenueDto
    {
        public int DoctorId { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public string SpecializationName { get; set; } = string.Empty;

        public int CompletedAppointments { get; set; }

        public decimal TotalRevenue { get; set; }

        public decimal AverageRevenuePerAppointment { get; set; }
    }
}
