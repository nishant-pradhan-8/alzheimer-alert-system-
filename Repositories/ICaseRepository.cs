using alzheimer_alert_system.Models;

namespace alzheimer_alert_system.Repositories;

public interface ICaseRepository
{
    Task<IReadOnlyList<MissingCase>> ListOpenByCaregiverAsync(string caregiverId, CancellationToken cancellationToken = default);

    Task<MissingCase?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);

    Task<MissingCase?> GetOpenByPatientIdAsync(int patientId, CancellationToken cancellationToken = default);

    Task<bool> HasOpenCaseForPatientAsync(int patientId, CancellationToken cancellationToken = default);

    Task<bool> HasAnyCaseForPatientAsync(int patientId, CancellationToken cancellationToken = default);

    Task AddAsync(MissingCase missingCase, CancellationToken cancellationToken = default);

    Task UpdateAsync(MissingCase missingCase, CancellationToken cancellationToken = default);

    Task AddUpdateAsync(CaseUpdate update, CancellationToken cancellationToken = default);

    Task<Sighting?> GetSightingByIdAsync(int sightingId, CancellationToken cancellationToken = default);

    Task AddSightingAsync(Sighting sighting, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Sighting>> ListSightingsByReporterAsync(
        string reporterId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MissingCase>> ListPendingAsync(CancellationToken cancellationToken = default);

    Task<int> CountByStatusAsync(CaseStatus status, CancellationToken cancellationToken = default);

    Task<int> CountSightingsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MissingCase>> ListFoundAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MissingCase>> ListAllAsync(CaseStatus? status, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Sighting>> ListPendingSightingsAsync(CancellationToken cancellationToken = default);

    Task UpdateSightingAsync(Sighting sighting, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MissingCase>> ListCreatedSinceAsync(
        DateTime sinceUtc,
        CancellationToken cancellationToken = default);
}

