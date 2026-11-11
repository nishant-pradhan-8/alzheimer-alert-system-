using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.ViewModels.Authority;

public class FoundReportDetailsViewModel
{
    public int Id { get; set; }

    public string Location { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? PhotoUrl { get; set; }

    public string? ContactName { get; set; }

    public string? ContactPhone { get; set; }

    public FoundReportStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public bool CanClose { get; set; }
}
