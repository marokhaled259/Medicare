namespace MediCare.Web.ViewModels;

public class AdminDashboardViewModel
{
    public int Patients { get; set; }
    public int Doctors { get; set; }
    public int PendingDoctors { get; set; }
    public int TodayAppointments { get; set; }
    public int OpenBranches { get; set; }
    public int ClosedBranches { get; set; }
}