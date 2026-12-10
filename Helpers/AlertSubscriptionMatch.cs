using System.Diagnostics;
using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.Helpers;

public static class AlertSubscriptionMatch
{
    static AlertSubscriptionMatch()
    {
        var districtWide = new AlertSubscription { Area = "Kathmandu", Municipality = "" };
        var tokha = new AlertSubscription { Area = "Kathmandu", Municipality = "Tokha" };
        Debug.Assert(Matches(districtWide, "Kathmandu", "Tokha"));
        Debug.Assert(Matches(tokha, "Kathmandu", "Tokha"));
        Debug.Assert(!Matches(tokha, "Kathmandu", "Kirtipur"));
        Debug.Assert(!Matches(tokha, "Lalitpur", "Tokha"));
        Debug.Assert(FormatLabel("Kathmandu", "") == "Kathmandu");
        Debug.Assert(FormatLabel("Kathmandu", "Tokha") == "Tokha, Kathmandu");
    }

    public static bool Matches(AlertSubscription subscription, string alertArea, string? caseMunicipality)
    {
        if (!string.Equals(subscription.Area.Trim(), alertArea.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var watched = NormalizeMunicipality(subscription.Municipality);
        if (watched.Length == 0)
        {
            return true;
        }

        return string.Equals(
            watched,
            NormalizeMunicipality(caseMunicipality),
            StringComparison.OrdinalIgnoreCase);
    }

    public static string NormalizeMunicipality(string? municipality) =>
        string.IsNullOrWhiteSpace(municipality) ? string.Empty : municipality.Trim();

    public static string FormatLabel(string area, string? municipality)
    {
        var district = area.Trim();
        var muni = NormalizeMunicipality(municipality);
        return muni.Length == 0 ? district : $"{muni}, {district}";
    }
}
