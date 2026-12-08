
namespace MediCare.Services.DTOs.Reports
{
    public class SpecializationRevenueDto
    {
        public int SpecializationId { get; set; }

        public string SpecializationName { get; set; } = string.Empty;

        public int CompletedAppointments { get; set; }

        public decimal TotalRevenue { get; set; }

        public decimal AverageRevenuePerAppointment { get; set; }
    }
}
