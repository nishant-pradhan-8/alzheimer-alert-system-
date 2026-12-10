using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.Models;

public class AlertSubscription
{
    public int Id { get; set; }

    [Required]
    [MaxLength(450)]
    public string VolunteerId { get; set; } = string.Empty;

    public ApplicationUser? Volunteer { get; set; }

    [Required]
    [MaxLength(100)]
    public string Area { get; set; } = string.Empty;

    // empty = entire district
    [MaxLength(100)]
    public string Municipality { get; set; } = string.Empty;

    [Required]
    [MaxLength(32)]
    public string Channel { get; set; } = AlertChannels.Email;

    public bool IsEnabled { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    [MaxLength(450)]
    public string CreatedBy { get; set; } = string.Empty;

    [MaxLength(450)]
    public string UpdatedBy { get; set; } = string.Empty;
}
