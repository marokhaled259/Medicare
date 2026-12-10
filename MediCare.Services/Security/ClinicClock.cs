using System.Globalization;
namespace MediCare.Services.Security;

public static class ClinicClock
{
    public static TimeZoneInfo Zone { get; } = TimeZoneInfo.FindSystemTimeZoneById(
        OperatingSystem.IsWindows() ? "Egypt Standard Time" : "Africa/Cairo");
    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);
    public static DateOnly Today => DateOnly.FromDateTime(Now);
    public static DateTime? AppointmentUtc(DateOnly date, TimeOnly time)
    {
        var local = date.ToDateTime(time, DateTimeKind.Unspecified);
        if (Zone.IsInvalidTime(local) || Zone.IsAmbiguousTime(local)) return null;
        return TimeZoneInfo.ConvertTimeToUtc(local, Zone);
    }
    public static string ReminderMessage(DateOnly date, TimeOnly time) =>
        string.Format(CultureInfo.InvariantCulture, "You have an appointment on {0:yyyy-MM-dd} at {1:HH:mm}. Cairo time.", date, time);
    public static string LegacyReminderMessage(DateOnly date, TimeOnly time) =>
        string.Format(CultureInfo.InvariantCulture, "You have an appointment on {0:yyyy-MM-dd} at {1:HH:mm}.", date, time);
}
