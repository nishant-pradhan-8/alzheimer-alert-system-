using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.ViewModels.Cases;

public class SightingResponseViewModel
{
    public int CaseId { get; set; }

    public int SightingId { get; set; }

    [Required]
    [MaxLength(2000)]
    [Display(Name = "Your response")]
    public string Message { get; set; } = string.Empty;
}
