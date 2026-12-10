namespace alzheimer_alert_system.ViewModels.Volunteer;

public class SubscriptionItemViewModel
{
    public int Id { get; set; }

    public string Area { get; set; } = string.Empty;

    public string Municipality { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public bool IsEnabled { get; set; }

    public string Channel { get; set; } = string.Empty;
}
