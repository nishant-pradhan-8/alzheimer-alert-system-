using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace alzheimer_alert_system.ViewModels.Cases;

public class ReportMissingViewModel
{
    public int PatientId { get; set; }

    [ValidateNever]
    public string PatientName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a province.")]
    [MaxLength(100)]
    [Display(Name = "Province")]
    public string LastSeenProvince { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a district.")]
    [MaxLength(100)]
    [Display(Name = "District")]
    public string LastSeenDistrict { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a municipality.")]
    [MaxLength(100)]
    [Display(Name = "Municipality")]
    public string LastSeenMunicipality { get; set; } = string.Empty;

    [MaxLength(300)]
    [Display(Name = "Landmark / detail (optional)")]
    public string? LastSeenLocation { get; set; }

    [Required]
    [Display(Name = "Last seen time")]
    [DataType(DataType.DateTime)]
    public DateTime LastSeenTime { get; set; } = DateTime.Now;

    [MaxLength(500)]
    [Display(Name = "Clothing / appearance")]
    public string? Clothing { get; set; }
}
