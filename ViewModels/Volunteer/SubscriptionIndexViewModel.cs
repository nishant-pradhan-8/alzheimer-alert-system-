namespace alzheimer_alert_system.ViewModels.Volunteer;

public class SubscriptionIndexViewModel
{
    public IReadOnlyList<SubscriptionItemViewModel> Subscriptions { get; set; } = [];

    public AddSubscriptionViewModel AddForm { get; set; } = new();
}