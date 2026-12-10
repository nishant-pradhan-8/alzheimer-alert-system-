namespace alzheimer_alert_system.ViewModels.Authority;

public class AuthorityDashboardViewModel
{
    public int ActiveCases { get; set; }

    public int FoundCases { get; set; }

    public int TotalSightings { get; set; }

    public double? AverageHoursToFind { get; set; }

    public int PendingReports { get; set; }

    public int PendingSightings { get; set; }

    public int PendingFoundReports { get; set; }

    public IReadOnlyList<PendingReportListItemViewModel> RecentPending { get; set; } = [];
}
