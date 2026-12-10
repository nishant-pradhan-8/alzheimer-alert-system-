using alzheimer_alert_system.ViewModels;
using alzheimer_alert_system.ViewModels.Public;

namespace alzheimer_alert_system.Services;

public record PublicActionResult(bool Succeeded, string Message, int? Id = null);

public interface IPublicService
{
    Task<HomeLandingViewModel> GetLandingAsync();

    Task<PublicAlertIndexViewModel> GetAlertsAsync(string? search, string? province, string? district, string? municipality);

    Task<PublicCaseDetailsViewModel?> GetCaseDetailsAsync(int caseId);

    Task<PublicSubmitSightingViewModel?> GetSubmitSightingFormAsync(int caseId);

    Task<PublicActionResult> SubmitSightingAsync(PublicSubmitSightingViewModel model);

    Task<PublicActionResult> SubmitFoundReportAsync(PublicFoundReportViewModel model);

    Task<IReadOnlyList<PublicArticleListItemViewModel>> ListPublishedArticlesAsync();

    Task<PublicArticleDetailsViewModel?> GetPublishedArticleAsync(int id);

    PublicContactsViewModel GetEmergencyContacts();
}
