namespace MediCare.Web.ViewModels;

public record PatientVisit(int AppointmentId, string Time, string Name, int Age, string[] Vitals, string? Allergies, string Reason, string Status);
public record NotificationItem(string Text, string Ago);

public class DoctorDashboardViewModel
{
    public string DoctorName { get; set; } = "Doctor";
    public string Specialty { get; set; } = "";
    public int AvgMinutes { get; set; }
    public List<PatientVisit> Patients { get; set; } = new();
    public List<NotificationItem> Notifications { get; set; } = new();
}