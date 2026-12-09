namespace alzheimer_alert_system.ViewModels.Authority;

public class PendingSightingListItemViewModel
{
    public int Id { get; set; }

    public int CaseId { get; set; }

    public string PatientName { get; set; } = string.Empty;

    public string? PhotoUrl { get; set; }

    public string Location { get; set; } = string.Empty;

    public DateTime SeenAt { get; set; }

    public DateTime CreatedAt { get; set; }
}
