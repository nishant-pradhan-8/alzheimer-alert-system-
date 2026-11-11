using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.Repositories;

public interface IFoundReportRepository
{
    Task AddAsync(FoundReport report, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FoundReport>> ListPendingAsync(CancellationToken cancellationToken = default);

    Task<FoundReport?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task UpdateAsync(FoundReport report, CancellationToken cancellationToken = default);
}
