using alzheimer_alert_system.Data;
using alzheimer_alert_system.Models;
using Microsoft.EntityFrameworkCore;

namespace alzheimer_alert_system.Repositories;

public class PatientRepository : IPatientRepository
{
    private readonly ApplicationDbContext _db;

    public PatientRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<Patient>> ListByCaregiverAsync(
        string caregiverId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Patients
            .AsNoTracking()
            .Where(p => p.CaregiverId == caregiverId)
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<Patient?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _db.Patients.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
    }

    public async Task AddAsync(Patient patient, CancellationToken cancellationToken = default)
    {
        _db.Patients.Add(patient);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Patient patient, CancellationToken cancellationToken = default)
    {
        _db.Patients.Update(patient);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Patient patient, CancellationToken cancellationToken = default)
    {
        _db.Patients.Remove(patient);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
