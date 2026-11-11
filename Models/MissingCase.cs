using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.Models;

public class MissingCase
{
    public int Id { get; set; }

    public int PatientId { get; set; }

    public Patient? Patient { get; set; }

    [Required]
    [MaxLength(100)]
    public string LastSeenProvince { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastSeenDistrict { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastSeenMunicipality { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? LastSeenLocation { get; set; }

    public DateTime LastSeenTime { get; set; }

    [MaxLength(500)]
    public string? Clothing { get; set; }

    public CaseStatus Status { get; set; } = CaseStatus.Pending;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    [MaxLength(450)]
    public string CreatedBy { get; set; } = string.Empty;

    [MaxLength(450)]
    public string UpdatedBy { get; set; } = string.Empty;

    public ICollection<CaseUpdate> Updates { get; set; } = new List<CaseUpdate>();

    public ICollection<Sighting> Sightings { get; set; } = new List<Sighting>();
}

