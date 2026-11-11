using alzheimer_alert_system.Models;
using alzheimer_alert_system.ViewModels.Authority;
using alzheimer_alert_system.ViewModels.Cases;

namespace alzheimer_alert_system.Services;

public record AuthorityActionResult(bool Succeeded, string Message, int? CaseId = null);

public interface IAuthorityService
{
    Task<AuthorityDashboardViewModel> GetDashboardAsync();

    Task<IReadOnlyList<PendingReportListItemViewModel>> ListPendingReportsAsync();

    Task<PendingReportDetailsViewModel?> GetPendingReportAsync(int id);

    Task<AuthorityActionResult> ApproveReportAsync(int id, string actorId);

    Task<AuthorityActionResult> RejectReportAsync(RejectReportViewModel model, string actorId);

    Task<IReadOnlyList<PendingSightingListItemViewModel>> ListPendingSightingsAsync();

    Task<PendingSightingDetailsViewModel?> GetPendingSightingAsync(int id);

    Task<AuthorityActionResult> VerifySightingAsync(int id, string actorId);

    Task<AuthorityActionResult> RejectSightingAsync(RejectSightingViewModel model, string actorId);

    Task<IReadOnlyList<FoundReportListItemViewModel>> ListPendingFoundReportsAsync();

    Task<FoundReportDetailsViewModel?> GetFoundReportAsync(int id);

    Task<AuthorityActionResult> CloseFoundReportAsync(int id, string actorId);

    Task<AuthorityCaseIndexViewModel> ListCasesAsync(CaseStatus? status);

    Task<AuthorityCaseDetailsViewModel?> GetCaseAsync(int id);

    Task<AuthorityActionResult> AddCaseNoteAsync(CaseNoteViewModel model, string actorId);

    Task<AuthorityActionResult> CloseCaseAsync(CaseNoteViewModel model, string actorId);

    Task<AuthorityActionResult> ReopenCaseAsync(int id, string actorId);
}
