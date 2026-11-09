using alzheimer_alert_system.Data;
using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.Repositories;

public class FoundReportRepository : IFoundReportRepository
{
    private readonly ApplicationDbContext _db;

    public FoundReportRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(FoundReport report, CancellationToken cancellationToken = default)
    {
        _db.FoundReports.Add(report);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
