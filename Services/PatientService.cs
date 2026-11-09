using alzheimer_alert_system.Models;
using alzheimer_alert_system.Repositories;
using alzheimer_alert_system.ViewModels.Patients;

namespace alzheimer_alert_system.Services;

public class PatientService : IPatientService
{
    private readonly IPatientRepository _patients;
    private readonly ICaseRepository _cases;
    private readonly ILogger<PatientService> _logger;

    public PatientService(
        IPatientRepository patients,
        ICaseRepository cases,
        ILogger<PatientService> logger)
    {
        _patients = patients;
        _cases = cases;
        _logger = logger;
    }

    public async Task<IReadOnlyList<PatientListItemViewModel>> ListForCaregiverAsync(string caregiverId)
    {
        var patients = await _patients.ListByCaregiverAsync(caregiverId);
        return patients.Select(ToListItem).ToList();
    }

    public async Task<PatientDetailsViewModel?> GetDetailsAsync(int id, string caregiverId)
    {
        var patient = await GetOwnedAsync(id, caregiverId);
        if (patient is null)
        {
            return null;
        }

        var openCase = await _cases.GetOpenByPatientIdAsync(id);

        return new PatientDetailsViewModel
        {
            Id = patient.Id,
            Name = patient.Name,
            Age = patient.Age,
            Gender = patient.Gender,
            PhotoUrl = patient.PhotoUrl,
            MedicalNotes = patient.MedicalNotes,
            FamiliarPlaces = patient.FamiliarPlaces,
            EmergencyContact = patient.EmergencyContact,
            UpdatedAt = patient.UpdatedAt,
            OpenCaseId = openCase?.Id
        };
    }

    public async Task<PatientFormViewModel?> GetForEditAsync(int id, string caregiverId)
    {
        var patient = await GetOwnedAsync(id, caregiverId);
        if (patient is null)
        {
            return null;
        }

        return new PatientFormViewModel
        {
            Id = patient.Id,
            Name = patient.Name,
            Age = patient.Age,
            Gender = patient.Gender,
            PhotoUrl = patient.PhotoUrl,
            MedicalNotes = patient.MedicalNotes,
            FamiliarPlaces = patient.FamiliarPlaces,
            EmergencyContact = patient.EmergencyContact
        };
    }

    public async Task<PatientResult> CreateAsync(PatientFormViewModel model, string caregiverId)
    {
        var now = DateTime.UtcNow;
        var patient = new Patient
        {
            CaregiverId = caregiverId,
            Name = model.Name.Trim(),
            Age = model.Age,
            Gender = model.Gender,
            PhotoUrl = NormalizeOptional(model.PhotoUrl),
            MedicalNotes = NormalizeOptional(model.MedicalNotes),
            FamiliarPlaces = NormalizeOptional(model.FamiliarPlaces),
            EmergencyContact = NormalizeOptional(model.EmergencyContact),
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = caregiverId,
            UpdatedBy = caregiverId
        };

        await _patients.AddAsync(patient);

        if (model.PhotoFile is { Length: > 0 })
        {
            // shortcut: ignore upload bytes and store a demo path; replace when real file storage lands
            patient.PhotoUrl = DemoPhotoPath(patient.Id);
            patient.UpdatedAt = DateTime.UtcNow;
            await _patients.UpdateAsync(patient);
        }

        _logger.LogInformation("Caregiver {CaregiverId} created patient {PatientId}", caregiverId, patient.Id);
        return new PatientResult(true, "Patient profile saved.", patient.Id);
    }

    public async Task<PatientResult> UpdateAsync(PatientFormViewModel model, string caregiverId)
    {
        var patient = await GetOwnedAsync(model.Id, caregiverId);
        if (patient is null)
        {
            return new PatientResult(false, "Patient not found.");
        }

        patient.Name = model.Name.Trim();
        patient.Age = model.Age;
        patient.Gender = model.Gender;
        patient.MedicalNotes = NormalizeOptional(model.MedicalNotes);
        patient.FamiliarPlaces = NormalizeOptional(model.FamiliarPlaces);
        patient.EmergencyContact = NormalizeOptional(model.EmergencyContact);
        patient.UpdatedAt = DateTime.UtcNow;
        patient.UpdatedBy = caregiverId;

        if (model.PhotoFile is { Length: > 0 })
        {
            // shortcut: ignore upload bytes and store a demo path; replace when real file storage lands
            patient.PhotoUrl = DemoPhotoPath(patient.Id);
        }
        else
        {
            patient.PhotoUrl = NormalizeOptional(model.PhotoUrl);
        }

        await _patients.UpdateAsync(patient);
        _logger.LogInformation("Caregiver {CaregiverId} updated patient {PatientId}", caregiverId, patient.Id);
        return new PatientResult(true, "Patient profile updated.", patient.Id);
    }

    public async Task<PatientResult> DeleteAsync(int id, string caregiverId)
    {
        var patient = await GetOwnedAsync(id, caregiverId);
        if (patient is null)
        {
            return new PatientResult(false, "Patient not found.");
        }

        if (await _cases.HasOpenCaseForPatientAsync(id))
        {
            return new PatientResult(false, "Cannot delete a patient with an open missing case. Mark the case found first.");
        }

        await _patients.DeleteAsync(patient);
        _logger.LogInformation("Caregiver {CaregiverId} deleted patient {PatientId}", caregiverId, id);
        return new PatientResult(true, "Patient profile removed.");
    }

    private async Task<Patient?> GetOwnedAsync(int id, string caregiverId)
    {
        var patient = await _patients.GetByIdAsync(id);
        if (patient is null || patient.CaregiverId != caregiverId)
        {
            return null;
        }

        return patient;
    }

    private static PatientListItemViewModel ToListItem(Patient patient) =>
        new()
        {
            Id = patient.Id,
            Name = patient.Name,
            Age = patient.Age,
            Gender = patient.Gender,
            PhotoUrl = patient.PhotoUrl
        };

    private static string DemoPhotoPath(int patientId) => $"/demo/patients/{patientId}.jpg";

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
