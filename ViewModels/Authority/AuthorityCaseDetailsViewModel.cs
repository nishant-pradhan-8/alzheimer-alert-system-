using alzheimer_alert_system.Models;
using alzheimer_alert_system.ViewModels.Cases;

namespace alzheimer_alert_system.ViewModels.Authority;

public class AuthorityCaseDetailsViewModel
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

    public DateTime UpdatedAt { get; set; }

    public string? CaregiverArea { get; set; }

    public bool CanClose { get; set; }

    public bool CanReopen { get; set; }

    public bool IsPendingReview { get; set; }

    public CaseNoteViewModel NoteForm { get; set; } = new();

    public CaseNoteViewModel CloseForm { get; set; } = new();

    public IReadOnlyList<SightingItemViewModel> Sightings { get; set; } = [];

    public IReadOnlyList<CaseUpdateItemViewModel> Timeline { get; set; } = [];
}
