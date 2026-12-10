using alzheimer_alert_system.ViewModels.Public;

namespace alzheimer_alert_system.ViewModels;

public class HomeLandingViewModel
{
    public IReadOnlyList<PublicAlertListItemViewModel> RecentAlerts { get; set; } = [];
}
