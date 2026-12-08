
namespace MediCare.Services.DTOs.Reports
{
    public class RevenueReportDto
    {
        // Report Period
        public DateOnly FromDate { get; set; }
        public DateOnly ToDate { get; set; }

        // Applied Filters
        public int? DoctorId { get; set; }
        public int? SpecializationId { get; set; }

        // Revenue Summary
        public decimal TotalRevenue { get; set; }
        public int CompletedAppointments { get; set; }
        public decimal AverageRevenuePerAppointment { get; set; }

        public string Currency { get; set; } = "EGP";

        // Detailed Reports
        public List<DoctorRevenueDto> RevenueByDoctor { get; set; } = new();

        public List<SpecializationRevenueDto> RevenueBySpecialization { get; set; } = new();

        public List<DailyRevenueDto> DailyRevenue { get; set; } = new();

        public DateTime GeneratedAt { get; set; }
    }
}
