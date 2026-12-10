namespace MediCare.Web.ViewModels;

public record Slot(string Time, bool Available);
public record DoctorOption(int DoctorId, string Name, string Specialty);

public class BookingViewModel
{
    public List<DoctorOption> Doctors { get; set; } = new();
    public int? DoctorId { get; set; }
    public List<DateTime> Days { get; set; } = new();
    public DateTime SelectedDay { get; set; } = DateTime.Today;
    public List<Slot> Morning { get; set; } = new();
    public List<Slot> Afternoon { get; set; } = new();
}

public class BookingRequest
{
    public int DoctorId { get; set; }
    public string Date { get; set; } = "";
    public string Time { get; set; } = "";
    public bool Telehealth { get; set; }
    public string? Reason { get; set; }
}