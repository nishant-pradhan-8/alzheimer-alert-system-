using alzheimer_alert_system.Data;
using alzheimer_alert_system.Models;
using Microsoft.EntityFrameworkCore;

namespace alzheimer_alert_system.Repositories;

public class CaseRepository : ICaseRepository
{
    private readonly ApplicationDbContext _db;

    public CaseRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<MissingCase>> ListOpenByCaregiverAsync(
        string caregiverId,
        CancellationToken cancellationToken = default)
    {
        return await OpenCasesQuery()
            .AsNoTracking()
            .Include(c => c.Patient)
            .Where(c => c.Patient!.CaregiverId == caregiverId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<MissingCase?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return _db.MissingCases
            .Include(c => c.Patient)
            .Include(c => c.Updates.OrderBy(u => u.CreatedAt))
            .Include(c => c.Sightings.OrderByDescending(s => s.SeenAt))
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public Task<Sighting?> GetSightingByIdAsync(int sightingId, CancellationToken cancellationToken = default)
    {
        return _db.Sightings.FirstOrDefaultAsync(s => s.Id == sightingId, cancellationToken);
    }


    public Task<MissingCase?> GetOpenByPatientIdAsync(int patientId, CancellationToken cancellationToken = default)
    {
        return OpenCasesQuery()
            .AsNoTracking()
            .Where(c => c.PatientId == patientId)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<bool> HasOpenCaseForPatientAsync(int patientId, CancellationToken cancellationToken = default)
    {
        return OpenCasesQuery().AnyAsync(c => c.PatientId == patientId, cancellationToken);
    }

    public async Task AddAsync(MissingCase missingCase, CancellationToken cancellationToken = default)
    {
        _db.MissingCases.Add(missingCase);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(MissingCase missingCase, CancellationToken cancellationToken = default)
    {
        _db.MissingCases.Update(missingCase);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddUpdateAsync(CaseUpdate update, CancellationToken cancellationToken = default)
    {
        _db.CaseUpdates.Add(update);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddSightingAsync(Sighting sighting, CancellationToken cancellationToken = default)
    {
        _db.Sightings.Add(sighting);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Sighting>> ListSightingsByReporterAsync(
        string reporterId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Sightings
            .AsNoTracking()
            .Include(s => s.Case!)
                .ThenInclude(c => c.Patient)
            .Where(s => s.ReporterId == reporterId)
            .OrderByDescending(s => s.SeenAt)
            .ToListAsync(cancellationToken);
    }

    private IQueryable<MissingCase> OpenCasesQuery() =>
        _db.MissingCases.Where(c => c.Status == CaseStatus.Pending || c.Status == CaseStatus.Active);
}
