using alzheimer_alert_system.Data;
using alzheimer_alert_system.Models;
using Microsoft.EntityFrameworkCore;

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

    public async Task<IReadOnlyList<FoundReport>> ListPendingAsync(CancellationToken cancellationToken = default)
    {
        return await _db.FoundReports
            .AsNoTracking()
            .Where(r => r.Status == FoundReportStatus.Pending)
            .OrderBy(r => r.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<FoundReport?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _db.FoundReports.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task UpdateAsync(FoundReport report, CancellationToken cancellationToken = default)
    {
        _db.FoundReports.Update(report);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
