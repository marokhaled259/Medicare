namespace MediCare.Web.ViewModels;

public record RxRow(int PrescriptionId, string DoctorName, string Specialization,
                    DateTime IssuedAt, string? Diagnosis, int ItemsCount);

public class MyPrescriptionsViewModel
{
    public List<RxRow> Items { get; set; } = new();
}
