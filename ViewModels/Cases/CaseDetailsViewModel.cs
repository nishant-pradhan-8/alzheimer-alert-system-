using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.ViewModels.Cases;

public class CaseDetailsViewModel
{
    public int Id { get; set; }

    public int PatientId { get; set; }

    public string PatientName { get; set; } = string.Empty;

    public CaseStatus Status { get; set; }

    public string LastSeenLocation { get; set; } = string.Empty;

    public DateTime LastSeenTime { get; set; }

    public string? Clothing { get; set; }

    public DateTime CreatedAt { get; set; }

    public bool CanMarkFound { get; set; }

    public IReadOnlyList<SightingItemViewModel> Sightings { get; set; } = [];

    public IReadOnlyList<CaseUpdateItemViewModel> Timeline { get; set; } = [];
}

