
namespace MediCare.Services.DTOs.Reports
{
    public class DailyRevenueDto
    {
        public DateOnly Date { get; set; }

        public int CompletedAppointments { get; set; }

        public decimal TotalRevenue { get; set; }

        public decimal AverageRevenuePerAppointment { get; set; }
    }
}
