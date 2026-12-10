using MediCare.Data.Enums;

namespace MediCare.Web.ViewModels;

public record AppointmentRow(int Id, string DoctorName, string Specialty, DateOnly Date, TimeOnly Start, TimeOnly End, AppointmentStatus Status, AppointmentType Type, string? Reason);

public class MyAppointmentsViewModel
{
    public int PageNumber { get; set; } = 1;
    public bool HasNextPage { get; set; }
    public List<AppointmentRow> Upcoming { get; set; } = new();
    public List<AppointmentRow> Past { get; set; } = new();
}