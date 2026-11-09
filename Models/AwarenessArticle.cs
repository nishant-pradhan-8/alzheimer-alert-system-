using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.Models;

public class AwarenessArticle
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(20000)]
    public string Content { get; set; } = string.Empty;

    /// <summary>Null means draft.</summary>
    public DateTime? PublishedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    [Required]
    [MaxLength(450)]
    public string CreatedBy { get; set; } = string.Empty;

    [Required]
    [MaxLength(450)]
    public string UpdatedBy { get; set; } = string.Empty;
}
