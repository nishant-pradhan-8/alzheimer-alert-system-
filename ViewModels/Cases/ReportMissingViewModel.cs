using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace alzheimer_alert_system.ViewModels.Cases;

public class ReportMissingViewModel
{
    public int PatientId { get; set; }

    [ValidateNever]
    public string PatientName { get; set; } = string.Empty;

    [Required]
    [MaxLength(300)]
    [Display(Name = "Last seen location")]
    public string LastSeenLocation { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Last seen time")]
    [DataType(DataType.DateTime)]
    public DateTime LastSeenTime { get; set; } = DateTime.Now;

    [MaxLength(500)]
    [Display(Name = "Clothing / appearance")]
    public string? Clothing { get; set; }
}

