namespace MediCare.Web.Security;

public static class ReminderActivation
{
    // Production and ordinary development remain opt-in. Local demo runs default on.
    public static bool ShouldEnable(bool? configured, bool development, bool demoConfigured)
        => configured ?? (development && demoConfigured);
}
