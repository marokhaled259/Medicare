namespace MediCare.Web.ViewModels;

public record PatientVisit(int AppointmentId, string When, bool IsToday, string Name, int Age, string? Allergies, string Reason, string Status, string Type);
public record NotificationItem(string Text, string Ago);

public class DoctorDashboardViewModel
{
    public string DoctorName { get; set; } = "Doctor";
    public string Specialty { get; set; } = "";
    public int AvgMinutes { get; set; }
    public bool IsAvailable { get; set; } = true;
    public List<PatientVisit> Patients { get; set; } = new();
}
