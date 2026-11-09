using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.ViewModels.Authority;

public class AuthorityCaseIndexViewModel
{
    public CaseStatus? StatusFilter { get; set; }

    public IReadOnlyList<AuthorityCaseListItemViewModel> Cases { get; set; } = [];
}
