using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.Repositories;

public interface IFoundReportRepository
{
    Task AddAsync(FoundReport report, CancellationToken cancellationToken = default);
}
