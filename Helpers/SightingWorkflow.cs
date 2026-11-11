using System.Diagnostics;
using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.Helpers;

/// <summary>
/// Shared sighting review wording so caregiver/authority and public filters stay aligned.
/// </summary>
public static class SightingWorkflow
{
    public const string UnverifiedPrefix = "Unverified sighting reported near ";

#if DEBUG
    static SightingWorkflow()
    {
        var pending = new Sighting
        {
            CaseId = 1,
            Province = "Bagmati",
            District = "Kathmandu",
            Municipality = "Kathmandu",
            Location = "Park",
            Status = SightingStatus.Pending
        };
        Debug.Assert(TryDecide(pending, SightingStatus.Verified, "a", "Caregiver", null, DateTime.UtcNow, out _, out _));
        Debug.Assert(pending.Status == SightingStatus.Verified);
        Debug.Assert(!IsPublicSafeTimelineMessage($"{UnverifiedPrefix}Park."));
        Debug.Assert(IsPublicSafeTimelineMessage("Caregiver verified sighting at Park."));
    }
#endif

    public static string PlaceLabel(Sighting sighting) =>
        NepalLocationCatalog.Format(
            sighting.Province,
            sighting.District,
            sighting.Municipality,
            sighting.Location);

    public static CaseUpdate CreateUnverifiedTimelineEntry(
        int caseId,
        string location,
        string actorId,
        DateTime utcNow) =>
        new()
        {
            CaseId = caseId,
            Message = $"{UnverifiedPrefix}{location}.",
            CreatedBy = actorId,
            CreatedAt = utcNow
        };

    public static bool TryDecide(
        Sighting sighting,
        SightingStatus decision,
        string actorId,
        string actorLabel,
        string? rejectReason,
        DateTime utcNow,
        out CaseUpdate? timelineEntry,
        out string error)
    {
        timelineEntry = null;
        error = string.Empty;

        if (sighting.Status != SightingStatus.Pending)
        {
            error = "Only pending sightings can be reviewed.";
            return false;
        }

        if (decision == SightingStatus.Rejected)
        {
            var reason = rejectReason?.Trim() ?? string.Empty;
            if (reason.Length == 0)
            {
                error = "Explain why this sighting is being rejected.";
                return false;
            }

            sighting.Status = SightingStatus.Rejected;
            sighting.UpdatedAt = utcNow;
            sighting.UpdatedBy = actorId;
            timelineEntry = new CaseUpdate
            {
                CaseId = sighting.CaseId,
                Message = $"{actorLabel} rejected sighting at {PlaceLabel(sighting)}: {reason}",
                CreatedBy = actorId,
                CreatedAt = utcNow
            };
            return true;
        }

        if (decision != SightingStatus.Verified)
        {
            error = "Invalid sighting decision.";
            return false;
        }

        sighting.Status = SightingStatus.Verified;
        sighting.UpdatedAt = utcNow;
        sighting.UpdatedBy = actorId;
        timelineEntry = new CaseUpdate
        {
            CaseId = sighting.CaseId,
            Message = $"{actorLabel} verified sighting at {PlaceLabel(sighting)}.",
            CreatedBy = actorId,
            CreatedAt = utcNow
        };
        return true;
    }

    public static bool IsPublicSafeTimelineMessage(string message) =>
        !message.StartsWith(UnverifiedPrefix, StringComparison.Ordinal)
        && !message.Contains("rejected sighting at ", StringComparison.OrdinalIgnoreCase);
}
