using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.ViewModels.Authority;

public class ChangeRoleViewModel
{
    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a role.")]
    [Display(Name = "Role")]
    public string Role { get; set; } = string.Empty;
}
