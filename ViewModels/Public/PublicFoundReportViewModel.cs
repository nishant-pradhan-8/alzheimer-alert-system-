using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace alzheimer_alert_system.ViewModels.Public;

public class PublicFoundReportViewModel
{
    [MaxLength(100)]
    [Display(Name = "Your name (optional)")]
    public string? ContactName { get; set; }

    [MaxLength(40)]
    [Display(Name = "Phone (optional)")]
    public string? ContactPhone { get; set; }

    [Required(ErrorMessage = "Enter where you saw them.")]
    [MaxLength(300)]
    [Display(Name = "Location")]
    public string Location { get; set; } = string.Empty;

    [Required(ErrorMessage = "Describe the person and what made you concerned.")]
    [MaxLength(2000)]
    [Display(Name = "What you noticed")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Photo (optional)")]
    public IFormFile? PhotoFile { get; set; }
}
