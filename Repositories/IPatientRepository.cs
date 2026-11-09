using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.Repositories;

public interface IPatientRepository
{
    Task<IReadOnlyList<Patient>> ListByCaregiverAsync(string caregiverId, CancellationToken cancellationToken = default);

    Task<Patient?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task AddAsync(Patient patient, CancellationToken cancellationToken = default);

    Task UpdateAsync(Patient patient, CancellationToken cancellationToken = default);

    Task DeleteAsync(Patient patient, CancellationToken cancellationToken = default);
}
