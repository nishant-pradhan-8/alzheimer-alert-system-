using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.ViewModels.Volunteer;

public class AddSubscriptionViewModel
{
    [Required(ErrorMessage = "Enter an area to watch.")]
    [MaxLength(100)]
    [Display(Name = "Area / region")]
    public string Area { get; set; } = string.Empty;
}
