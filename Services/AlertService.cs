using alzheimer_alert_system.Models;
using alzheimer_alert_system.Repositories;
using alzheimer_alert_system.ViewModels.Cases;
using alzheimer_alert_system.ViewModels.Volunteer;

namespace alzheimer_alert_system.Services;

public class AlertService : IAlertService
{
    private readonly IAlertRepository _alerts;
    private readonly ICaseRepository _cases;
    private readonly ILogger<AlertService> _logger;

    public AlertService(
        IAlertRepository alerts,
        ICaseRepository cases,
        ILogger<AlertService> logger)
    {
        _alerts = alerts;
        _cases = cases;
        _logger = logger;
    }

    public async Task CreateForCaseAsync(int caseId, string area, string message, string actorId)
    {
        var now = DateTime.UtcNow;
        var alert = new Alert
        {
            CaseId = caseId,
            Area = ResolveArea(area),
            Message = message.Trim(),
            SentAt = now,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = actorId,
            UpdatedBy = actorId
        };

        await _alerts.AddAsync(alert);
        _logger.LogInformation(
            "Created alert {AlertId} for case {CaseId} in area {Area}",
            alert.Id,
            caseId,
            alert.Area);
    }

    public async Task EnsureDefaultSubscriptionAsync(string volunteerId, string? profileArea)
    {
        var area = ResolveArea(profileArea);
        if (string.Equals(area, AlertAreas.Unspecified, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var existing = await _alerts.FindSubscriptionAsync(volunteerId, area);
        if (existing is not null)
        {
            return;
        }

        var now = DateTime.UtcNow;
        await _alerts.AddSubscriptionAsync(new AlertSubscription
        {
            VolunteerId = volunteerId,
            Area = area,
            Channel = AlertChannels.Email,
            IsEnabled = true,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = volunteerId,
            UpdatedBy = volunteerId
        });

        _logger.LogInformation(
            "Created default alert subscription for volunteer {VolunteerId} in {Area}",
            volunteerId,
            area);
    }

    public async Task<VolunteerDashboardViewModel> GetDashboardAsync(string volunteerId, string? profileArea)
    {
        await EnsureDefaultSubscriptionAsync(volunteerId, profileArea);

        var areas = await ResolveWatchAreasAsync(volunteerId, profileArea);
        var alerts = await _alerts.ListActiveForAreasAsync(areas);

        return new VolunteerDashboardViewModel
        {
            WatchAreas = areas,
            Alerts = alerts.Select(ToAlertItem).ToList()
        };
    }

    public async Task<VolunteerCaseDetailsViewModel?> GetVolunteerCaseDetailsAsync(
        int caseId,
        string volunteerId,
        string? profileArea)
    {
        await EnsureDefaultSubscriptionAsync(volunteerId, profileArea);

        var areas = await ResolveWatchAreasAsync(volunteerId, profileArea);
        var alert = await _alerts.GetActiveByCaseIdAsync(caseId);
        if (alert?.Case?.Patient is null)
        {
            return null;
        }

        if (!areas.Contains(alert.Area, StringComparer.OrdinalIgnoreCase))
        {
            return null;
        }

        var missingCase = await _cases.GetByIdWithDetailsAsync(caseId);
        if (missingCase?.Patient is null)
        {
            return null;
        }

        if (missingCase.Status is not (CaseStatus.Pending or CaseStatus.Active))
        {
            return null;
        }

        var patient = missingCase.Patient;
        return new VolunteerCaseDetailsViewModel
        {
            CaseId = missingCase.Id,
            AlertArea = alert.Area,
            AlertMessage = alert.Message,
            PatientName = patient.Name,
            PatientAge = patient.Age,
            PatientGender = patient.Gender,
            PhotoUrl = patient.PhotoUrl,
            Status = missingCase.Status,
            LastSeenLocation = missingCase.LastSeenLocation,
            LastSeenTime = missingCase.LastSeenTime,
            Clothing = missingCase.Clothing,
            CreatedAt = missingCase.CreatedAt,
            Timeline = missingCase.Updates
                .OrderBy(u => u.CreatedAt)
                .Select(u => new CaseUpdateItemViewModel
                {
                    Message = u.Message,
                    CreatedAt = u.CreatedAt
                })
                .ToList(),
            Sightings = missingCase.Sightings
                .OrderByDescending(s => s.SeenAt)
                .Select(s => new SightingItemViewModel
                {
                    Id = s.Id,
                    Location = s.Location,
                    Description = s.Description,
                    PhotoUrl = s.PhotoUrl,
                    SeenAt = s.SeenAt,
                    Status = s.Status
                })
                .ToList()
        };
    }

    private async Task<IReadOnlyList<string>> ResolveWatchAreasAsync(string volunteerId, string? profileArea)
    {
        var subscriptions = await _alerts.ListSubscriptionsAsync(volunteerId);
        var enabled = subscriptions
            .Where(s => s.IsEnabled)
            .Select(s => s.Area.Trim())
            .Where(a => a.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (enabled.Count > 0)
        {
            return enabled;
        }

        var fallback = ResolveArea(profileArea);
        return string.Equals(fallback, AlertAreas.Unspecified, StringComparison.OrdinalIgnoreCase)
            ? []
            : [fallback];
    }

    private static VolunteerAlertItemViewModel ToAlertItem(Alert alert)
    {
        var missingCase = alert.Case!;
        var patient = missingCase.Patient!;
        return new VolunteerAlertItemViewModel
        {
            AlertId = alert.Id,
            CaseId = alert.CaseId,
            Area = alert.Area,
            Message = alert.Message,
            SentAt = alert.SentAt,
            PatientName = patient.Name,
            PatientAge = patient.Age,
            PatientGender = patient.Gender,
            PhotoUrl = patient.PhotoUrl,
            Status = missingCase.Status,
            LastSeenLocation = missingCase.LastSeenLocation,
            LastSeenTime = missingCase.LastSeenTime
        };
    }

    private static string ResolveArea(string? area) =>
        string.IsNullOrWhiteSpace(area) ? AlertAreas.Unspecified : area.Trim();
}
