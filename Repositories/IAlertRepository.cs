using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.Repositories;

public interface IAlertRepository
{
    Task AddAsync(Alert alert, CancellationToken cancellationToken = default);

    Task<bool> AnyForCaseAsync(int caseId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Alert>> ListActiveForAreasAsync(
        IReadOnlyCollection<string> areas,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Alert>> ListActiveAsync(
        string? searchName = null,
        string? province = null,
        string? district = null,
        string? municipality = null,
        CancellationToken cancellationToken = default);

    Task<Alert?> GetActiveByCaseIdAsync(int caseId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AlertSubscription>> ListSubscriptionsAsync(
        string volunteerId,
        CancellationToken cancellationToken = default);

    Task<AlertSubscription?> FindSubscriptionAsync(
        string volunteerId,
        string area,
        string municipality,
        CancellationToken cancellationToken = default);

    Task AddSubscriptionAsync(AlertSubscription subscription, CancellationToken cancellationToken = default);

    Task<AlertSubscription?> GetSubscriptionByIdAsync(int id, CancellationToken cancellationToken = default);

    Task UpdateSubscriptionAsync(AlertSubscription subscription, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> ListEnabledSubscriberEmailsByAreaAsync(
        string area,
        string? municipality,
        CancellationToken cancellationToken = default);
}
