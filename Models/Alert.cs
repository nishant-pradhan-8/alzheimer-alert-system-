using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.Models;

public class Alert
{
    public int Id { get; set; }

    public int CaseId { get; set; }

    public MissingCase? Case { get; set; }

    [Required]
    [MaxLength(500)]
    public string Message { get; set; } = string.Empty;

    public DateTime SentAt { get; set; }

    [Required]
    [MaxLength(100)]
    public string Area { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    [MaxLength(450)]
    public string CreatedBy { get; set; } = string.Empty;

    [MaxLength(450)]
    public string UpdatedBy { get; set; } = string.Empty;
}
