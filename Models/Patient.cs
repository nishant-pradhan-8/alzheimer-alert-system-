using System.ComponentModel.DataAnnotations;

namespace alzheimer_alert_system.Models;

public class Patient
{
    public int Id { get; set; }

    [Required]
    [MaxLength(450)]
    public string CaregiverId { get; set; } = string.Empty;

    public ApplicationUser? Caregiver { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 130)]
    public int Age { get; set; }

    public Gender Gender { get; set; }

    [MaxLength(500)]
    public string? PhotoUrl { get; set; }

    [MaxLength(2000)]
    public string? MedicalNotes { get; set; }

    [MaxLength(1000)]
    public string? FamiliarPlaces { get; set; }

    [MaxLength(200)]
    public string? EmergencyContact { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    [MaxLength(450)]
    public string CreatedBy { get; set; } = string.Empty;

    [MaxLength(450)]
    public string UpdatedBy { get; set; } = string.Empty;
}
