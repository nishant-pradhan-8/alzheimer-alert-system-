using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace alzheimer_alert_system.ViewModels.Public;

public class PublicSubmitSightingViewModel
{
    public int CaseId { get; set; }

    public string PatientName { get; set; } = string.Empty;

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

    [Required(ErrorMessage = "Describe what you saw.")]
    [MaxLength(2000)]
    [Display(Name = "What you saw")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Photo (optional)")]
    public IFormFile? PhotoFile { get; set; }

    [Required]
    [Display(Name = "Seen at")]
    [DataType(DataType.DateTime)]
    public DateTime SeenAt { get; set; }
}
