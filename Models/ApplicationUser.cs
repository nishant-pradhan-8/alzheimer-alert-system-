using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace alzheimer_alert_system.Models;

public class ApplicationUser : IdentityUser
{
    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Area { get; set; }
}
