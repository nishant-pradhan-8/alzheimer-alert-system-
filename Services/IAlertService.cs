using alzheimer_alert_system.ViewModels.Volunteer;

namespace alzheimer_alert_system.Services;

public record SubscriptionResult(bool Succeeded, string Message);

public record SightingResult(bool Succeeded, string Message, int? SightingId = null);

public interface IAlertService
{
    Task CreateForCaseAsync(int caseId, string area, string message, string actorId);

    Task EnsureDefaultSubscriptionAsync(string volunteerId, string? profileArea);

    Task<VolunteerDashboardViewModel> GetDashboardAsync(string volunteerId, string? profileArea);

    Task<VolunteerCaseDetailsViewModel?> GetVolunteerCaseDetailsAsync(
        int caseId,
        string volunteerId,
        string? profileArea);

    Task<SubscriptionIndexViewModel> GetSubscriptionsAsync(string volunteerId, string? profileArea);

    Task<SubscriptionResult> AddSubscriptionAsync(string volunteerId, AddSubscriptionViewModel model);

    Task<SubscriptionResult> ToggleSubscriptionAsync(string volunteerId, int subscriptionId);

    Task<SubmitSightingViewModel?> GetSubmitSightingFormAsync(
        int caseId,
        string volunteerId,
        string? profileArea);

    Task<SightingResult> SubmitSightingAsync(
        SubmitSightingViewModel model,
        string volunteerId,
        string? profileArea);

    Task<VolunteerSightingHistoryViewModel> ListMySightingsAsync(string volunteerId);
}
