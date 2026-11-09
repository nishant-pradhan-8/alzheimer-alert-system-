using alzheimer_alert_system.ViewModels.Patients;

namespace alzheimer_alert_system.ViewModels.Caregiver;

public class CaregiverDashboardViewModel
{
    public IReadOnlyList<PatientListItemViewModel> Patients { get; set; } = [];
}
