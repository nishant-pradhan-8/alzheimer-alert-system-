using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.Models;

public class CaseUpdate
{
    public int Id { get; set; }

    public int CaseId { get; set; }

    public MissingCase? Case { get; set; }

    [Required]
    [MaxLength(2000)]
    public string Message { get; set; } = string.Empty;

    [Required]
    [MaxLength(450)]
    public string CreatedBy { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
