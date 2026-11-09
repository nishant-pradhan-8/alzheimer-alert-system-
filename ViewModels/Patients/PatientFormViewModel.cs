using System.ComponentModel.DataAnnotations;
using alzheimer_alert_system.Models;
using Microsoft.AspNetCore.Http;

namespace alzheimer_alert_system.ViewModels.Patients;

public class PatientFormViewModel
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    [Display(Name = "Full name")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Range(0, 130, ErrorMessage = "Age must be between 0 and 130.")]
    public int Age { get; set; }

    [Required]
    [Display(Name = "Gender")]
    public Gender Gender { get; set; }

    [MaxLength(500)]
    [Display(Name = "Photo URL")]
    public string? PhotoUrl { get; set; }

    [Display(Name = "Photo file")]
    public IFormFile? PhotoFile { get; set; }

    [MaxLength(2000)]
    [Display(Name = "Medical notes")]
    public string? MedicalNotes { get; set; }

    [MaxLength(1000)]
    [Display(Name = "Familiar places")]
    public string? FamiliarPlaces { get; set; }

    [MaxLength(200)]
    [Display(Name = "Emergency contact")]
    public string? EmergencyContact { get; set; }
}
