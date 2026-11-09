using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.ViewModels.Authority;

public class CaseNoteViewModel
{
    public int CaseId { get; set; }

    [Required(ErrorMessage = "Enter a note.")]
    [MaxLength(2000)]
    [Display(Name = "Note")]
    public string Message { get; set; } = string.Empty;
}
