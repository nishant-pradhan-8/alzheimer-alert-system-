using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.ViewModels.Cases;

public class RejectSightingViewModel
{
    public int CaseId { get; set; }

    public int SightingId { get; set; }

    [Required(ErrorMessage = "Explain why this sighting is being rejected.")]
    [MaxLength(2000)]
    [Display(Name = "Rejection reason")]
    public string Reason { get; set; } = string.Empty;
}
