
namespace MediCare.Services.DTOs.Dashboard
{
    public class AdminDashboardDto
    {
        // User Statistics
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int TotalPatients { get; set; }
        public int TotalDoctors { get; set; }
        public int ActiveDoctors { get; set; }
        public int PendingDoctors { get; set; }
        public int TotalSpecializations { get; set; }

        // Appointment Statistics
        public int TotalAppointments { get; set; }
        public int TodayAppointments { get; set; }
        public int PendingAppointments { get; set; }
        public int ConfirmedAppointments { get; set; }
        public int RejectedAppointments { get; set; }
        public int CancelledAppointments { get; set; }
        public int InProgressAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int NoShowAppointments { get; set; }

        // Revenue Statistics
        public decimal TotalRevenue { get; set; }
        public decimal TodayRevenue { get; set; }
        public decimal MonthlyRevenue { get; set; }
        public string Currency { get; set; } = "EGP";

        // Performance Statistics
        public decimal CompletionRate { get; set; }
        public decimal CancellationRate { get; set; }
        public decimal NoShowRate { get; set; }

        public DateTime GeneratedAt { get; set; }
    }
}
