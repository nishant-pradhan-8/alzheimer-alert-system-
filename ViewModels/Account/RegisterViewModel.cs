using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.ViewModels.Account;

public class RegisterViewModel
{
    [Required]
    [MaxLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Phone]
    [Display(Name = "Phone")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Choose a province.")]
    [MaxLength(100)]
    [Display(Name = "Province")]
    public string? Province { get; set; }

    [Required(ErrorMessage = "Choose a district.")]
    [MaxLength(100)]
    [Display(Name = "District")]
    public string? Area { get; set; }

    [Required(ErrorMessage = "Choose a municipality.")]
    [MaxLength(100)]
    [Display(Name = "Municipality")]
    public string? Municipality { get; set; }

    [Required]
    [Display(Name = "Role")]
    public string Role { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm password")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
