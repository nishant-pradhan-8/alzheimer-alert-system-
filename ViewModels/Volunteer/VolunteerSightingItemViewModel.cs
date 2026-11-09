using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.ViewModels.Volunteer;

public class VolunteerSightingItemViewModel
{
    public int Id { get; set; }

    public int CaseId { get; set; }

    public string PatientName { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? PhotoUrl { get; set; }

    public DateTime SeenAt { get; set; }

    public SightingStatus Status { get; set; }

    public bool CaseIsOpen { get; set; }
}
