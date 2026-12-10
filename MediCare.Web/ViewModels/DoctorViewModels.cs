namespace MediCare.Web.ViewModels;

public class DoctorCardViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Specialization { get; set; } = "";
    public string City { get; set; } = "";
    public string? ProfileImageUrl { get; set; }
    public decimal ConsultationFee { get; set; }
    public string Currency { get; set; } = "EGP";
    public int YearsOfExperience { get; set; }
    public bool IsAvailable { get; set; } = true;
    public bool HasAvatar => !string.IsNullOrWhiteSpace(ProfileImageUrl) && ProfileImageUrl.StartsWith("/");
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
    public int TotalDoctors { get; set; }
    public int TotalSpecialties { get; set; }
    public int TotalBranches { get; set; }
    public bool AllowOnlineAppointments { get; set; } = true;
    public List<SpecializationChipViewModel> Specializations { get; set; } = new();
    public List<DoctorCardViewModel> Doctors { get; set; } = new();
}

public class DoctorListViewModel
{
    public int PageNumber { get; set; } = 1;
    public bool HasNextPage { get; set; }
    public int TotalCount { get; set; }
    public string? Query { get; set; }
    public string? Specialty { get; set; }
    public string? City { get; set; }
    public List<string> Specializations { get; set; } = new();
    public List<DoctorCardViewModel> Doctors { get; set; } = new();
}

public class DoctorScheduleItemViewModel
{
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}

public class DoctorCertificateSummaryViewModel
{
    public string CertificateName { get; set; } = "";
    public string IssuingOrganization { get; set; } = "";
    public DateOnly IssueDate { get; set; }
}

public class DoctorVacationNoticeViewModel
{
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsOngoing { get; set; }
}

public class DoctorDetailsViewModel
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public string Initials => DoctorCardViewModel.MakeInitials(FullName);
    public string? ProfileImageUrl { get; set; }
    public bool HasAvatar => !string.IsNullOrWhiteSpace(ProfileImageUrl) && ProfileImageUrl.StartsWith("/");
    public string Specialization { get; set; } = "";
    public string? Bio { get; set; }
    public decimal ConsultationFee { get; set; }
    public string Currency { get; set; } = "EGP";
    public int YearsOfExperience { get; set; }
    public int AppointmentDuration { get; set; } = 30;
    public string LicenseNumber { get; set; } = "";
    public bool IsAvailable { get; set; } = true;
    public bool AllowOnlineAppointments { get; set; } = true;
    public string City { get; set; } = "";
    public string? ClinicAddress { get; set; }
    public DoctorVacationNoticeViewModel? UpcomingVacation { get; set; }
    public List<DoctorScheduleItemViewModel> Schedules { get; set; } = new();
    public List<DoctorCertificateSummaryViewModel> Certificates { get; set; } = new();
}
