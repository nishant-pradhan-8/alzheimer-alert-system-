using alzheimer_alert_system.ViewModels.Cases;

namespace alzheimer_alert_system.Services;

public record CaseResult(bool Succeeded, string Message, int? CaseId = null);

public interface ICaseService
{
    Task<IReadOnlyList<CaseListItemViewModel>> ListOpenForCaregiverAsync(string caregiverId);

    Task<CaseDetailsViewModel?> GetDetailsAsync(int id, string caregiverId);

    Task<ReportMissingViewModel?> GetReportFormAsync(int patientId, string caregiverId);

    Task<CaseResult> ReportMissingAsync(ReportMissingViewModel model, string caregiverId);

    Task<CaseResult> MarkFoundAsync(int id, string caregiverId);

    Task<CaseResult> VerifySightingAsync(int caseId, int sightingId, string caregiverId);

    Task<CaseResult> RejectSightingAsync(RejectSightingViewModel model, string caregiverId);

    Task<bool> HasOpenCaseForPatientAsync(int patientId);
}

