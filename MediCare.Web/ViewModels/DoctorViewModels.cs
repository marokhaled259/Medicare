namespace MediCare.Web.ViewModels;

public class DoctorCardViewModel
{
    public int Id { get; set; }                       // ASSUMPTION: Doctor.Id is int
    public string FullName { get; set; } = "";
    public string Specialization { get; set; } = "";
    public string City { get; set; } = "";
    public string Initials => MakeInitials(FullName);

    public static string MakeInitials(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            .Where(p => !p.Equals("Dr.", StringComparison.OrdinalIgnoreCase) && !p.Equals("Dr", StringComparison.OrdinalIgnoreCase))
                            .Take(2);
        var s = string.Concat(parts.Select(p => char.ToUpperInvariant(p[0])));
        return s.Length > 0 ? s : "?";
    }
}

public class SpecializationChipViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class HomeViewModel
{
    public List<SpecializationChipViewModel> Specializations { get; set; } = new();
    public List<DoctorCardViewModel> Doctors { get; set; } = new();   // first 6 active doctors
}

public class DoctorListViewModel
{
    public int PageNumber { get; set; } = 1;
    public bool HasNextPage { get; set; }
    public string? Query { get; set; }
    public string? Specialty { get; set; }
    public List<DoctorCardViewModel> Doctors { get; set; } = new();
}

public class DoctorDetailsViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Initials => DoctorCardViewModel.MakeInitials(FullName);
    public string Specialization { get; set; } = "";
    public string City { get; set; } = "";
    public string? ClinicAddress { get; set; }
}
