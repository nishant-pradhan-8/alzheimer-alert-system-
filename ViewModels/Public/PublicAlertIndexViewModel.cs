using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.ViewModels.Public;

public class PublicAlertIndexViewModel
{
    [Display(Name = "Name")]
    [MaxLength(100)]
    public string? Search { get; set; }

    [Display(Name = "District")]
    [MaxLength(100)]
    public string? Area { get; set; }

    public bool HasFilters =>
        !string.IsNullOrWhiteSpace(Search)
        || !string.IsNullOrWhiteSpace(Area);

    public IReadOnlyList<PublicAlertListItemViewModel> Alerts { get; set; } = [];
}
