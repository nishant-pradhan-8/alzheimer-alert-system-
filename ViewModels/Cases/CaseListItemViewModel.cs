using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.ViewModels.Cases;

public class CaseListItemViewModel
{
    public int Id { get; set; }

    public int PatientId { get; set; }

    public string PatientName { get; set; } = string.Empty;

    public string? PatientPhotoUrl { get; set; }

    public CaseStatus Status { get; set; }

    public string LastSeenLocation { get; set; } = string.Empty;

    public DateTime LastSeenTime { get; set; }

    public DateTime CreatedAt { get; set; }
}
