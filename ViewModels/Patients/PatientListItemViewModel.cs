using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.ViewModels.Patients;

public class PatientListItemViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int Age { get; set; }

    public Gender Gender { get; set; }

    public string? PhotoUrl { get; set; }

    public string? EmergencyContact { get; set; }
}
