using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.ViewModels.Public;

public class PublicAlertIndexViewModel
{
    [Display(Name = "Name")]
    [MaxLength(100)]
    public string? Search { get; set; }

    [Display(Name = "Province")]
    [MaxLength(100)]
    public string? Province { get; set; }

    [Display(Name = "District")]
    [MaxLength(100)]
    public string? District { get; set; }

    [Display(Name = "Municipality")]
    [MaxLength(100)]
    public string? Municipality { get; set; }

    public bool HasFilters =>
        !string.IsNullOrWhiteSpace(Search)
        || !string.IsNullOrWhiteSpace(Province)
        || !string.IsNullOrWhiteSpace(District)
        || !string.IsNullOrWhiteSpace(Municipality);

    public IReadOnlyList<PublicAlertListItemViewModel> Alerts { get; set; } = [];
}
