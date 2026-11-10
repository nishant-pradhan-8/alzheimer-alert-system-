using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.ViewModels.Volunteer;

public class AddSubscriptionViewModel
{
    [Required(ErrorMessage = "Choose a district to watch.")]
    [MaxLength(100)]
    [Display(Name = "District")]
    public string Area { get; set; } = string.Empty;
}
