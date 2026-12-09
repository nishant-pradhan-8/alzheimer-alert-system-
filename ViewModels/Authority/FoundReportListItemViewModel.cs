namespace alzheimer_alert_system.ViewModels.Authority;

public class FoundReportListItemViewModel
{
    public int Id { get; set; }

    public string Location { get; set; } = string.Empty;

    public string? PhotoUrl { get; set; }

    public string DescriptionPreview { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
