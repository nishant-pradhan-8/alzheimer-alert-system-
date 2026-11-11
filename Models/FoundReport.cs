using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.Models;

public class FoundReport
{
    public int Id { get; set; }

    [MaxLength(450)]
    public string? ReporterId { get; set; }

    public ApplicationUser? Reporter { get; set; }

    [MaxLength(100)]
    public string? ContactName { get; set; }

    [MaxLength(40)]
    public string? ContactPhone { get; set; }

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

    public FoundReportStatus Status { get; set; } = FoundReportStatus.Pending;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    [Required]
    [MaxLength(450)]
    public string CreatedBy { get; set; } = string.Empty;

    [Required]
    [MaxLength(450)]
    public string UpdatedBy { get; set; } = string.Empty;
}
