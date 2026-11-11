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

    [Required(ErrorMessage = "Choose a province.")]
    [MaxLength(100)]
    [Display(Name = "Province")]
    public string Province { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a district.")]
    [MaxLength(100)]
    [Display(Name = "District")]
    public string District { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a municipality.")]
    [MaxLength(100)]
    [Display(Name = "Municipality")]
    public string Municipality { get; set; } = string.Empty;

    [MaxLength(300)]
    [Display(Name = "Landmark / detail (optional)")]
    public string? Location { get; set; }

    [Required(ErrorMessage = "Describe the person and what made you concerned.")]
    [MaxLength(2000)]
    [Display(Name = "What you noticed")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Photo (optional)")]
    public IFormFile? PhotoFile { get; set; }
}
