namespace alzheimer_alert_system.ViewModels.Authority;

public class AnalyticsViewModel
{
    public IReadOnlyList<MonthCountViewModel> CasesByMonth { get; set; } = [];

    public IReadOnlyList<AreaCountViewModel> CasesByArea { get; set; } = [];
}

public class MonthCountViewModel
{
    public int Year { get; set; }

    public int Month { get; set; }

    public string Label { get; set; } = string.Empty;

    public int Count { get; set; }
}

public class AreaCountViewModel
{
    public string Area { get; set; } = string.Empty;

    public int Count { get; set; }
}
