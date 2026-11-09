namespace alzheimer_alert_system.Models;

public sealed record PublicEmergencyContactItem(string Name, string Number, string Notes);

public static class PublicEmergencyContacts
{
    public static IReadOnlyList<PublicEmergencyContactItem> All { get; } =
    [
        new(
            "Nepal Police emergency",
            "100",
            "Call immediately if someone is in immediate danger or you need dispatch help."),
        new(
            "Ambulance / medical emergency",
            "102",
            "Use when the person needs urgent medical attention."),
        new(
            "SafeReturn community desk",
            "01-555-0199",
            "Demo helpline for coordinating missing-person alerts in this app."),
        new(
            "Alzheimer's family support (demo)",
            "9800-000-700",
            "Guidance on approaching someone who may be confused or lost.")
    ];
}
