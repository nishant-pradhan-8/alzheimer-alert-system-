using alzheimer_alert_system.ViewModels.Patients;

namespace alzheimer_alert_system.Services;

public record PatientResult(bool Succeeded, string Message, int? PatientId = null);

public interface IPatientService
{
    Task<IReadOnlyList<PatientListItemViewModel>> ListForCaregiverAsync(string caregiverId);

    Task<PatientDetailsViewModel?> GetDetailsAsync(int id, string caregiverId);

    Task<PatientFormViewModel?> GetForEditAsync(int id, string caregiverId);

    Task<PatientResult> CreateAsync(PatientFormViewModel model, string caregiverId);

    Task<PatientResult> UpdateAsync(PatientFormViewModel model, string caregiverId);

    Task<PatientResult> DeleteAsync(int id, string caregiverId);
}
