using alzheimer_alert_system.Models;
using alzheimer_alert_system.ViewModels.Cases;

namespace alzheimer_alert_system.ViewModels.Authority;

public class PendingSightingDetailsViewModel
{
    public int Id { get; set; }

    public int CaseId { get; set; }

    public string PatientName { get; set; } = string.Empty;

    public CaseStatus CaseStatus { get; set; }

    public string Location { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? PhotoUrl { get; set; }

    public DateTime SeenAt { get; set; }

    public SightingStatus Status { get; set; }

    public bool CanDecide { get; set; }

    public RejectSightingViewModel RejectForm { get; set; } = new();
}
