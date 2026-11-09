using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.ViewModels.Authority;

public class RejectReportViewModel
{
    public int CaseId { get; set; }

    [Required(ErrorMessage = "Explain why this report is being rejected.")]
    [MaxLength(2000)]
    [Display(Name = "Rejection reason")]
    public string Reason { get; set; } = string.Empty;
}
