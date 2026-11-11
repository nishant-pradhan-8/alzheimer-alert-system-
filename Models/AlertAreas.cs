namespace alzheimer_alert_system.Models;

public static class AlertAreas
{
    // shortcut: placeholder until every case has LastSeenDistrict; Authority can refine later
    public const string Unspecified = "Unspecified";

    public static IReadOnlyList<string> Districts => Helpers.NepalLocationCatalog.Districts;

    public static bool TryResolve(string? input, out string district) =>
        Helpers.NepalLocationCatalog.TryResolveDistrict(input, out district);

    public static bool IsDistrict(string? input) => TryResolve(input, out _);
}
