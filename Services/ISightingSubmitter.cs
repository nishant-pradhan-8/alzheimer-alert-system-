using alzheimer_alert_system.Helpers;
using alzheimer_alert_system.Models;
using alzheimer_alert_system.Repositories;

namespace alzheimer_alert_system.Services;

public record SightingEnqueueRequest(
    int CaseId,
    string? ReporterId,
    string Province,
    string District,
    string Municipality,
    string? Location,
    string Description,
    string? PhotoUrl,
    DateTime SeenAtUtc,
    string CreatedBy);

public record SightingEnqueueResult(bool Succeeded, string Message, int? SightingId = null);

public interface ISightingSubmitter
{
    Task<SightingEnqueueResult> EnqueueAsync(
        SightingEnqueueRequest request,
        CancellationToken cancellationToken = default);
}

/// <summary>Used when SightingService__BaseUrl is unset — insert via EF like before.</summary>
public sealed class LocalSightingSubmitter : ISightingSubmitter
{
    private readonly ICaseRepository _cases;

    public LocalSightingSubmitter(ICaseRepository cases)
    {
        _cases = cases;
    }

    public async Task<SightingEnqueueResult> EnqueueAsync(
        SightingEnqueueRequest request,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var sighting = new Sighting
        {
            CaseId = request.CaseId,
            ReporterId = request.ReporterId,
            Province = request.Province,
            District = request.District,
            Municipality = request.Municipality,
            Location = request.Location,
            Description = request.Description,
            PhotoUrl = request.PhotoUrl,
            SeenAt = request.SeenAtUtc,
            Status = SightingStatus.Pending,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = request.CreatedBy,
            UpdatedBy = request.CreatedBy
        };

        await _cases.AddSightingAsync(sighting, cancellationToken);
        await _cases.AddUpdateAsync(
            SightingWorkflow.CreateUnverifiedTimelineEntry(
                request.CaseId,
                SightingWorkflow.PlaceLabel(sighting),
                request.CreatedBy,
                now),
            cancellationToken);

        return new SightingEnqueueResult(
            true,
            "Sighting posted as unverified. Thank you for helping.",
            sighting.Id);
    }
}
