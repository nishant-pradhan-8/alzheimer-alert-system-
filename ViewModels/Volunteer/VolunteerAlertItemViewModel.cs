using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.ViewModels.Volunteer;

public class VolunteerAlertItemViewModel
{
    public int AlertId { get; set; }

    public int CaseId { get; set; }

    public string Area { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public DateTime SentAt { get; set; }

    public string PatientName { get; set; } = string.Empty;

    public int PatientAge { get; set; }

    public Gender PatientGender { get; set; }

    public string? PhotoUrl { get; set; }

    public CaseStatus Status { get; set; }

    public string LastSeenLocation { get; set; } = string.Empty;

    public DateTime LastSeenTime { get; set; }
}
