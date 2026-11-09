using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.ViewModels.Patients;

public class PatientDetailsViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int Age { get; set; }

    public Gender Gender { get; set; }

    public string? PhotoUrl { get; set; }

    public string? MedicalNotes { get; set; }

    public string? FamiliarPlaces { get; set; }

    public string? EmergencyContact { get; set; }

    public DateTime UpdatedAt { get; set; }

    public int? OpenCaseId { get; set; }

    public bool HasOpenCase => OpenCaseId.HasValue;
}

