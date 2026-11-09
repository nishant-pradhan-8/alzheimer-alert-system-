namespace alzheimer_alert_system.Models;

public static class AppRoles
{
    public const string Caregiver = "Caregiver";
    public const string Volunteer = "Volunteer";
    public const string Authority = "Authority";

    public static readonly string[] All = [Caregiver, Volunteer, Authority];

    public static readonly string[] Registrable = [Caregiver, Volunteer];
}
