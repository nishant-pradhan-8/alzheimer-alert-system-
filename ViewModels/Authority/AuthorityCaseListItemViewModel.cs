using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.ViewModels.Authority;

public class AuthorityCaseListItemViewModel
{
    public int Id { get; set; }

    public string PatientName { get; set; } = string.Empty;

    public string? PhotoUrl { get; set; }

    public CaseStatus Status { get; set; }

    public string LastSeenLocation { get; set; } = string.Empty;

    public DateTime LastSeenTime { get; set; }

    public DateTime UpdatedAt { get; set; }
}
