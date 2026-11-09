using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.ViewModels.Public;

public class PublicAlertIndexViewModel
{
    [Display(Name = "Name")]
    [MaxLength(100)]
    public string? Search { get; set; }

    [Display(Name = "Area")]
    [MaxLength(100)]
    public string? Area { get; set; }

    [Display(Name = "Last seen from")]
    [DataType(DataType.Date)]
    public DateTime? From { get; set; }

    [Display(Name = "Last seen to")]
    [DataType(DataType.Date)]
    public DateTime? To { get; set; }

    public bool HasFilters =>
        !string.IsNullOrWhiteSpace(Search)
        || !string.IsNullOrWhiteSpace(Area)
        || From.HasValue
        || To.HasValue;

    public IReadOnlyList<PublicAlertListItemViewModel> Alerts { get; set; } = [];
}
