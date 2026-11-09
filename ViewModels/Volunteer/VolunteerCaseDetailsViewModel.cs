using alzheimer_alert_system.Models;
using alzheimer_alert_system.ViewModels.Cases;

namespace alzheimer_alert_system.ViewModels.Volunteer;

public class VolunteerCaseDetailsViewModel
{
    public int CaseId { get; set; }

    public string AlertArea { get; set; } = string.Empty;

    public string AlertMessage { get; set; } = string.Empty;

    public string PatientName { get; set; } = string.Empty;

    public int PatientAge { get; set; }

    public Gender PatientGender { get; set; }

    public string? PhotoUrl { get; set; }

    public CaseStatus Status { get; set; }

    public string LastSeenLocation { get; set; } = string.Empty;

    public DateTime LastSeenTime { get; set; }

    public string? Clothing { get; set; }

    public DateTime CreatedAt { get; set; }

    public IReadOnlyList<CaseUpdateItemViewModel> Timeline { get; set; } = [];

    public IReadOnlyList<SightingItemViewModel> Sightings { get; set; } = [];
}
