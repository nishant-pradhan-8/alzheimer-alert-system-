using alzheimer_alert_system.ViewModels.Volunteer;

namespace alzheimer_alert_system.Services;

public interface IAlertService
{
    Task CreateForCaseAsync(int caseId, string area, string message, string actorId);

    Task EnsureDefaultSubscriptionAsync(string volunteerId, string? profileArea);

    Task<VolunteerDashboardViewModel> GetDashboardAsync(string volunteerId, string? profileArea);

    Task<VolunteerCaseDetailsViewModel?> GetVolunteerCaseDetailsAsync(
        int caseId,
        string volunteerId,
        string? profileArea);
}
