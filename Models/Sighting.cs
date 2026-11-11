using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.Models;

public class Sighting
{
    public int Id { get; set; }

    public int CaseId { get; set; }

    public MissingCase? Case { get; set; }

    [MaxLength(450)]
    public string? ReporterId { get; set; }

    public ApplicationUser? Reporter { get; set; }

    [Required]
    [MaxLength(100)]
    public string Province { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string District { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Municipality { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Location { get; set; }

    [Required]
    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? PhotoUrl { get; set; }

    public DateTime SeenAt { get; set; }

    public SightingStatus Status { get; set; } = SightingStatus.Pending;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    [MaxLength(450)]
    public string CreatedBy { get; set; } = string.Empty;

    [MaxLength(450)]
    public string UpdatedBy { get; set; } = string.Empty;
}
