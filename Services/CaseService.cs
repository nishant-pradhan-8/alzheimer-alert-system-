using alzheimer_alert_system.Helpers;
using alzheimer_alert_system.Models;
using alzheimer_alert_system.Repositories;
using alzheimer_alert_system.ViewModels.Cases;

namespace alzheimer_alert_system.Services;

public class CaseService : ICaseService
{
    private readonly ICaseRepository _cases;
    private readonly IPatientRepository _patients;
    private readonly ILogger<CaseService> _logger;

    public CaseService(
        ICaseRepository cases,
        IPatientRepository patients,
        ILogger<CaseService> logger)
    {
        _cases = cases;
        _patients = patients;
        _logger = logger;
    }

    public async Task<IReadOnlyList<CaseListItemViewModel>> ListOpenForCaregiverAsync(string caregiverId)
    {
        var cases = await _cases.ListOpenByCaregiverAsync(caregiverId);
        return cases.Select(ToListItem).ToList();
    }

    public async Task<CaseDetailsViewModel?> GetDetailsAsync(int id, string caregiverId)
    {
        var missingCase = await GetOwnedAsync(id, caregiverId);
        if (missingCase is null || missingCase.Patient is null)
        {
            return null;
        }

        return new CaseDetailsViewModel
        {
            Id = missingCase.Id,
            PatientId = missingCase.PatientId,
            PatientName = missingCase.Patient.Name,
            Status = missingCase.Status,
            LastSeenLocation = NepalLocationCatalog.FormatCase(missingCase),
            LastSeenTime = missingCase.LastSeenTime,
            Clothing = missingCase.Clothing,
            CreatedAt = missingCase.CreatedAt,
            CanMarkFound = missingCase.Status is CaseStatus.Pending or CaseStatus.Active,
            Sightings = missingCase.Sightings
                .OrderByDescending(s => s.SeenAt)
                .Select(s => new SightingItemViewModel
                {
                    Id = s.Id,
                    Location = SightingWorkflow.PlaceLabel(s),
                    Description = s.Description,
                    PhotoUrl = s.PhotoUrl,
                    SeenAt = s.SeenAt,
                    Status = s.Status
                })
                .ToList(),
            Timeline = missingCase.Updates
                .OrderBy(u => u.CreatedAt)
                .Select(u => new CaseUpdateItemViewModel
                {
                    Message = u.Message,
                    CreatedAt = u.CreatedAt
                })
                .ToList()
        };
    }

    public async Task<ReportMissingViewModel?> GetReportFormAsync(int patientId, string caregiverId)
    {
        var patient = await GetOwnedPatientAsync(patientId, caregiverId);
        if (patient is null)
        {
            return null;
        }

        if (await _cases.HasOpenCaseForPatientAsync(patientId))
        {
            return null;
        }

        var nowLocal = DateTime.Now;
        return new ReportMissingViewModel
        {
            PatientId = patient.Id,
            PatientName = patient.Name,
            // datetime-local inputs reject seconds/fractional seconds
            LastSeenTime = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, nowLocal.Hour, nowLocal.Minute, 0)
        };
    }

    public async Task<CaseResult> ReportMissingAsync(ReportMissingViewModel model, string caregiverId)
    {
        var patient = await GetOwnedPatientAsync(model.PatientId, caregiverId);
        if (patient is null)
        {
            return new CaseResult(false, "Patient not found.");
        }

        if (await _cases.HasOpenCaseForPatientAsync(model.PatientId))
        {
            return new CaseResult(false, "This patient already has an open missing case.");
        }

        var lastSeenUtc = ToUtc(model.LastSeenTime);
        if (lastSeenUtc > DateTime.UtcNow.AddMinutes(5))
        {
            return new CaseResult(false, "Last seen time cannot be in the future.");
        }

        if (!NepalLocationCatalog.TryCanonicalPath(
                model.LastSeenProvince,
                model.LastSeenDistrict,
                model.LastSeenMunicipality,
                out var province,
                out var district,
                out var municipality))
        {
            return new CaseResult(false, "Choose a valid province, district, and municipality.");
        }

        var now = DateTime.UtcNow;
        var detail = NormalizeOptional(model.LastSeenLocation);
        var place = NepalLocationCatalog.Format(province, district, municipality, detail);
        var missingCase = new MissingCase
        {
            PatientId = model.PatientId,
            LastSeenProvince = province,
            LastSeenDistrict = district,
            LastSeenMunicipality = municipality,
            LastSeenLocation = detail,
            LastSeenTime = lastSeenUtc,
            Clothing = NormalizeOptional(model.Clothing),
            Status = CaseStatus.Pending,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = caregiverId,
            UpdatedBy = caregiverId,
            Updates =
            [
                new CaseUpdate
                {
                    Message = $"Reported missing near {place}.",
                    CreatedBy = caregiverId,
                    CreatedAt = now
                }
            ]
        };

        await _cases.AddAsync(missingCase);

        _logger.LogInformation(
            "Caregiver {CaregiverId} reported patient {PatientId} missing as case {CaseId}",
            caregiverId,
            model.PatientId,
            missingCase.Id);

        return new CaseResult(true, "Missing person report submitted. Waiting for authority review.", missingCase.Id);
    }

    public async Task<CaseResult> MarkFoundAsync(int id, string caregiverId)
    {
        var missingCase = await GetOwnedAsync(id, caregiverId);
        if (missingCase is null)
        {
            return new CaseResult(false, "Case not found.");
        }

        if (missingCase.Status == CaseStatus.Closed)
        {
            return new CaseResult(false, "Closed cases cannot be marked found.");
        }

        if (missingCase.Status == CaseStatus.Found)
        {
            return new CaseResult(false, "This case is already marked found.");
        }

        var now = DateTime.UtcNow;
        missingCase.Status = CaseStatus.Found;
        missingCase.UpdatedAt = now;
        missingCase.UpdatedBy = caregiverId;
        await _cases.UpdateAsync(missingCase);

        await _cases.AddUpdateAsync(new CaseUpdate
        {
            CaseId = missingCase.Id,
            Message = "Marked as found by caregiver.",
            CreatedBy = caregiverId,
            CreatedAt = now
        });

        _logger.LogInformation("Caregiver {CaregiverId} marked case {CaseId} found", caregiverId, id);
        return new CaseResult(true, "Case marked as found.", missingCase.Id);
    }

    public async Task<CaseResult> VerifySightingAsync(int caseId, int sightingId, string caregiverId)
    {
        var decision = await DecideOwnedSightingAsync(
            caseId,
            sightingId,
            caregiverId,
            SightingStatus.Verified,
            rejectReason: null);

        if (decision.Succeeded)
        {
            _logger.LogInformation(
                "Caregiver {CaregiverId} verified sighting {SightingId} on case {CaseId}",
                caregiverId,
                sightingId,
                caseId);
        }

        return decision;
    }

    public async Task<CaseResult> RejectSightingAsync(RejectSightingViewModel model, string caregiverId)
    {
        var decision = await DecideOwnedSightingAsync(
            model.CaseId,
            model.SightingId,
            caregiverId,
            SightingStatus.Rejected,
            model.Reason);

        if (decision.Succeeded)
        {
            _logger.LogInformation(
                "Caregiver {CaregiverId} rejected sighting {SightingId} on case {CaseId}",
                caregiverId,
                model.SightingId,
                model.CaseId);
        }

        return decision;
    }

    private async Task<CaseResult> DecideOwnedSightingAsync(
        int caseId,
        int sightingId,
        string caregiverId,
        SightingStatus decision,
        string? rejectReason)
    {
        var missingCase = await GetOwnedAsync(caseId, caregiverId);
        if (missingCase is null)
        {
            return new CaseResult(false, "Case not found.");
        }

        var sighting = await _cases.GetSightingByIdAsync(sightingId);
        if (sighting is null || sighting.CaseId != caseId)
        {
            return new CaseResult(false, "Sighting not found on this case.");
        }

        if (!SightingWorkflow.TryDecide(
                sighting,
                decision,
                caregiverId,
                "Caregiver",
                rejectReason,
                DateTime.UtcNow,
                out var timelineEntry,
                out var error))
        {
            return new CaseResult(false, error, missingCase.Id);
        }

        await _cases.UpdateSightingAsync(sighting);
        await _cases.AddUpdateAsync(timelineEntry!);

        var message = decision == SightingStatus.Verified
            ? "Sighting verified."
            : "Sighting rejected.";
        return new CaseResult(true, message, missingCase.Id);
    }

    public Task<bool> HasOpenCaseForPatientAsync(int patientId) =>
        _cases.HasOpenCaseForPatientAsync(patientId);

    private async Task<MissingCase?> GetOwnedAsync(int id, string caregiverId)
    {
        var missingCase = await _cases.GetByIdWithDetailsAsync(id);
        if (missingCase?.Patient is null || missingCase.Patient.CaregiverId != caregiverId)
        {
            return null;
        }

        return missingCase;
    }

    private async Task<Patient?> GetOwnedPatientAsync(int patientId, string caregiverId)
    {
        var patient = await _patients.GetByIdAsync(patientId);
        if (patient is null || patient.CaregiverId != caregiverId)
        {
            return null;
        }

        return patient;
    }

    private static CaseListItemViewModel ToListItem(MissingCase missingCase) =>
        new()
        {
            Id = missingCase.Id,
            PatientId = missingCase.PatientId,
            PatientName = missingCase.Patient?.Name ?? "Unknown",
            PatientPhotoUrl = missingCase.Patient?.PhotoUrl,
            Status = missingCase.Status,
            LastSeenLocation = NepalLocationCatalog.FormatCase(missingCase),
            LastSeenTime = missingCase.LastSeenTime,
            CreatedAt = missingCase.CreatedAt
        };

    private static DateTime ToUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime()
        };

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
