
namespace MediCare.Services.DTOs.Dashboard
{
    public class DashboardChartDto
    {
        public List<string> Labels { get; set; } = new();

        public List<decimal> Values { get; set; } = new();
    }
}
