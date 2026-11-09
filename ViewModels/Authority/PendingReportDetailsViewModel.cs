using alzheimer_alert_system.Models;
using alzheimer_alert_system.ViewModels.Cases;

namespace alzheimer_alert_system.ViewModels.Authority;

public class PendingReportDetailsViewModel
{
    public int Id { get; set; }

    public string PatientName { get; set; } = string.Empty;

    public int PatientAge { get; set; }

    public Gender PatientGender { get; set; }

    public string? PhotoUrl { get; set; }

    public string? MedicalNotes { get; set; }

    public string? FamiliarPlaces { get; set; }

    public string? EmergencyContact { get; set; }

    public CaseStatus Status { get; set; }

    public string LastSeenLocation { get; set; } = string.Empty;

    public DateTime LastSeenTime { get; set; }

    public string? Clothing { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? CaregiverArea { get; set; }

    public bool CanDecide { get; set; }

    public RejectReportViewModel RejectForm { get; set; } = new();

    public IReadOnlyList<CaseUpdateItemViewModel> Timeline { get; set; } = [];
}
