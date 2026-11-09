namespace alzheimer_alert_system.ViewModels.Volunteer;

public class VolunteerDashboardViewModel
{
    public IReadOnlyList<string> WatchAreas { get; set; } = [];

    public IReadOnlyList<VolunteerAlertItemViewModel> Alerts { get; set; } = [];
}
