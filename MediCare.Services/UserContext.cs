namespace MediCare.Services;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Doctor = "Doctor";
    public const string Patient = "Patient";
}

/// <summary>The current caller (id comes from ClaimTypes.NameIdentifier).</summary>
public record UserContext(string UserId, string Role)
{
    public bool IsAdmin => Role == Roles.Admin;
    public bool IsDoctor => Role == Roles.Doctor;
    public bool IsPatient => Role == Roles.Patient;
}
