using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace alzheimer_alert_system.ViewModels.Public;

public class PublicSubmitSightingViewModel
{
    public int CaseId { get; set; }

    public string PatientName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter where you saw them.")]
    [MaxLength(300)]
    [Display(Name = "Location")]
    public string Location { get; set; } = string.Empty;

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
