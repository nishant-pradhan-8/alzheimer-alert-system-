using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.ViewModels.Cases;

public class SightingItemViewModel
{
    public int Id { get; set; }

    public string Location { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? PhotoUrl { get; set; }

    public DateTime SeenAt { get; set; }

    public SightingStatus Status { get; set; }
}
