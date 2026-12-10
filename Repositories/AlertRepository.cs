using alzheimer_alert_system.Data;
using alzheimer_alert_system.Helpers;
using alzheimer_alert_system.Models;
using Microsoft.EntityFrameworkCore;

namespace alzheimer_alert_system.Repositories;

public class AlertRepository : IAlertRepository
{
    private readonly ApplicationDbContext _db;

    public AlertRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(Alert alert, CancellationToken cancellationToken = default)
    {
        _db.Alerts.Add(alert);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> AnyForCaseAsync(int caseId, CancellationToken cancellationToken = default)
    {
        return _db.Alerts.AnyAsync(a => a.CaseId == caseId, cancellationToken);
    }

    public async Task<IReadOnlyList<Alert>> ListActiveForAreasAsync(
        IReadOnlyCollection<string> areas,
        CancellationToken cancellationToken = default)
    {
        if (areas.Count == 0)
        {
            return [];
        }

        var normalized = areas
            .Select(NormalizeArea)
            .Where(a => a.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalized.Count == 0)
        {
            return [];
        }

        // shortcut: avoid array.Contains — EF/net interprets it as ReadOnlySpan and blows up
        var alerts = await _db.Alerts
            .AsNoTracking()
            .Include(a => a.Case!)
                .ThenInclude(c => c.Patient)
            .Where(a => a.Case!.Status == CaseStatus.Active)
            .OrderByDescending(a => a.SentAt)
            .ToListAsync(cancellationToken);

        return alerts
            .Where(a => normalized.Contains(NormalizeArea(a.Area), StringComparer.OrdinalIgnoreCase))
            .ToList();
    }

    public async Task<IReadOnlyList<Alert>> ListActiveAsync(
        string? searchName = null,
        string? province = null,
        string? district = null,
        string? municipality = null,
        CancellationToken cancellationToken = default)
    {
        var alerts = await _db.Alerts
            .AsNoTracking()
            .Include(a => a.Case!)
                .ThenInclude(c => c.Patient)
            .Where(a => a.Case!.Status == CaseStatus.Active)
            .OrderByDescending(a => a.SentAt)
            .ToListAsync(cancellationToken);

        IEnumerable<Alert> filtered = alerts;

        if (!string.IsNullOrWhiteSpace(searchName))
        {
            var needle = searchName.Trim();
            filtered = filtered.Where(a =>
                a.Case?.Patient?.Name.Contains(needle, StringComparison.OrdinalIgnoreCase) == true);
        }

        if (!string.IsNullOrWhiteSpace(municipality))
        {
            var needle = municipality.Trim();
            filtered = filtered.Where(a =>
                string.Equals(a.Case?.LastSeenMunicipality?.Trim(), needle, StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(district))
            {
                var districtNeedle = district.Trim();
                filtered = filtered.Where(a =>
                    string.Equals(a.Case?.LastSeenDistrict?.Trim(), districtNeedle, StringComparison.OrdinalIgnoreCase));
            }
        }
        else if (!string.IsNullOrWhiteSpace(district))
        {
            var needle = NormalizeArea(district);
            filtered = filtered.Where(a =>
                string.Equals(NormalizeArea(a.Area), needle, StringComparison.OrdinalIgnoreCase));
        }
        else if (!string.IsNullOrWhiteSpace(province))
        {
            var districts = NepalLocationCatalog.GetDistricts(province)
                .Select(NormalizeArea)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            filtered = filtered.Where(a => districts.Contains(NormalizeArea(a.Area)));
        }

        return filtered.ToList();
    }

    public Task<Alert?> GetActiveByCaseIdAsync(int caseId, CancellationToken cancellationToken = default)
    {
        return _db.Alerts
            .AsNoTracking()
            .Include(a => a.Case!)
                .ThenInclude(c => c.Patient)
            .Where(a => a.CaseId == caseId && a.Case!.Status == CaseStatus.Active)
            .OrderByDescending(a => a.SentAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AlertSubscription>> ListSubscriptionsAsync(
        string volunteerId,
        CancellationToken cancellationToken = default)
    {
        return await _db.AlertSubscriptions
            .AsNoTracking()
            .Where(s => s.VolunteerId == volunteerId)
            .OrderBy(s => s.Area)
            .ThenBy(s => s.Municipality)
            .ToListAsync(cancellationToken);
    }

    public Task<AlertSubscription?> FindSubscriptionAsync(
        string volunteerId,
        string area,
        string municipality,
        CancellationToken cancellationToken = default)
    {
        var normalizedArea = NormalizeArea(area);
        var normalizedMunicipality = AlertSubscriptionMatch.NormalizeMunicipality(municipality);
        return _db.AlertSubscriptions
            .FirstOrDefaultAsync(
                s => s.VolunteerId == volunteerId
                    && s.Area.ToLower() == normalizedArea.ToLower()
                    && s.Municipality.ToLower() == normalizedMunicipality.ToLower(),
                cancellationToken);
    }

    public async Task AddSubscriptionAsync(
        AlertSubscription subscription,
        CancellationToken cancellationToken = default)
    {
        _db.AlertSubscriptions.Add(subscription);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<AlertSubscription?> GetSubscriptionByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return _db.AlertSubscriptions.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public async Task UpdateSubscriptionAsync(
        AlertSubscription subscription,
        CancellationToken cancellationToken = default)
    {
        _db.AlertSubscriptions.Update(subscription);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> ListEnabledSubscriberEmailsByAreaAsync(
        string area,
        string? municipality,
        CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeArea(area);
        if (normalized.Length == 0)
        {
            return [];
        }

        var caseMunicipality = AlertSubscriptionMatch.NormalizeMunicipality(municipality);

        return await _db.AlertSubscriptions
            .AsNoTracking()
            .Where(s =>
                s.IsEnabled
                && s.Channel == AlertChannels.Email
                && s.Area.ToLower() == normalized.ToLower()
                && (s.Municipality == ""
                    || s.Municipality.ToLower() == caseMunicipality.ToLower()))
            .Join(
                _db.Users,
                s => s.VolunteerId,
                u => u.Id,
                (_, u) => u.Email)
            .Where(email => email != null && email != "")
            .Select(email => email!)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    private static string NormalizeArea(string area) => area.Trim();
}
