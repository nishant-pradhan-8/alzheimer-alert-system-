using alzheimer_alert_system.Helpers;
using alzheimer_alert_system.Models;
using alzheimer_alert_system.Repositories;
using alzheimer_alert_system.ViewModels.Cases;
using alzheimer_alert_system.ViewModels.Volunteer;
using Microsoft.AspNetCore.Identity;

namespace alzheimer_alert_system.Services;

public class AlertService : IAlertService
{
    private readonly IAlertRepository _alerts;
    private readonly ICaseRepository _cases;
    private readonly IFileStorage _files;
    private readonly IAlertNotifier _notifier;
    private readonly ISightingSubmitter _sightings;
    private readonly UserManager<ApplicationUser> _users;
    private readonly ILogger<AlertService> _logger;

    public AlertService(
        IAlertRepository alerts,
        ICaseRepository cases,
        IFileStorage files,
        IAlertNotifier notifier,
        ISightingSubmitter sightings,
        UserManager<ApplicationUser> users,
        ILogger<AlertService> logger)
    {
        _alerts = alerts;
        _cases = cases;
        _files = files;
        _notifier = notifier;
        _sightings = sightings;
        _users = users;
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

        await NotifyApprovalAsync(caseId, alert.Area);
    }

    private async Task NotifyApprovalAsync(int caseId, string area)
    {
        var missingCase = await _cases.GetByIdWithDetailsAsync(caseId);
        var patientName = missingCase?.Patient?.Name?.Trim();
        if (string.IsNullOrEmpty(patientName))
        {
            patientName = "a patient";
        }

        var location = missingCase is not null
            ? NepalLocationCatalog.FormatCase(missingCase)
            : area;
        var placeLabel = AlertSubscriptionMatch.FormatLabel(area, missingCase?.LastSeenMunicipality);

        // email → item; caregiver message wins if they also watch the area
        var byEmail = new Dictionary<string, AlertNotifyItem>(StringComparer.OrdinalIgnoreCase);

        foreach (var email in await _alerts.ListEnabledSubscriberEmailsByAreaAsync(
                     area,
                     missingCase?.LastSeenMunicipality))
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                continue;
            }

            byEmail[email.Trim()] = new AlertNotifyItem(
                email.Trim(),
                TruncateSubject($"Missing person alert — {placeLabel}"),
                $"{patientName} was reported missing near {location}. " +
                $"The case is now active in your watched area ({placeLabel}).");
        }

        var caregiverId = missingCase?.Patient?.CaregiverId;
        if (!string.IsNullOrWhiteSpace(caregiverId))
        {
            var caregiver = await _users.FindByIdAsync(caregiverId);
            var caregiverEmail = caregiver?.Email?.Trim();
            if (!string.IsNullOrWhiteSpace(caregiverEmail))
            {
                byEmail[caregiverEmail] = new AlertNotifyItem(
                    caregiverEmail,
                    TruncateSubject("Your missing person report is live"),
                    $"Your report for {patientName} was approved by Authority and is now live. " +
                    $"Volunteers watching {area} have been notified.");
            }
        }

        if (byEmail.Count == 0)
        {
            return;
        }

        await _notifier.NotifyAsync(byEmail.Values.ToList());
    }

    private static string TruncateSubject(string subject) =>
        subject.Length <= 100 ? subject : subject[..100];

    public async Task EnsureDefaultSubscriptionAsync(string volunteerId, string? profileArea)
    {
        var area = ResolveArea(profileArea);
        if (string.Equals(area, AlertAreas.Unspecified, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var existing = await _alerts.FindSubscriptionAsync(volunteerId, area, string.Empty);
        if (existing is not null)
        {
            return;
        }

        var now = DateTime.UtcNow;
        await _alerts.AddSubscriptionAsync(new AlertSubscription
        {
            VolunteerId = volunteerId,
            Area = area,
            Municipality = string.Empty,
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

        var watches = await ResolveWatchSubscriptionsAsync(volunteerId, profileArea);
        var districts = watches
            .Select(s => s.Area.Trim())
            .Where(a => a.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var alerts = await _alerts.ListActiveForAreasAsync(districts);

        return new VolunteerDashboardViewModel
        {
            WatchAreas = watches
                .Select(s => AlertSubscriptionMatch.FormatLabel(s.Area, s.Municipality))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            Alerts = alerts
                .Where(a => watches.Any(s =>
                    AlertSubscriptionMatch.Matches(s, a.Area, a.Case?.LastSeenMunicipality)))
                .Select(ToAlertItem)
                .ToList()
        };
    }

    public async Task<VolunteerCaseDetailsViewModel?> GetVolunteerCaseDetailsAsync(
        int caseId,
        string volunteerId,
        string? profileArea)
    {
        await EnsureDefaultSubscriptionAsync(volunteerId, profileArea);

        var watches = await ResolveWatchSubscriptionsAsync(volunteerId, profileArea);
        var alert = await _alerts.GetActiveByCaseIdAsync(caseId);
        if (alert?.Case?.Patient is null)
        {
            return null;
        }

        if (!watches.Any(s =>
                AlertSubscriptionMatch.Matches(s, alert.Area, alert.Case.LastSeenMunicipality)))
        {
            return null;
        }

        var missingCase = await _cases.GetByIdWithDetailsAsync(caseId);
        if (missingCase?.Patient is null)
        {
            return null;
        }

        if (missingCase.Status != CaseStatus.Active)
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
            LastSeenLocation = NepalLocationCatalog.FormatCase(missingCase),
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
                    Location = SightingWorkflow.PlaceLabel(s),
                    Description = s.Description,
                    PhotoUrl = s.PhotoUrl,
                    SeenAt = s.SeenAt,
                    Status = s.Status
                })
                .ToList()
        };
    }

    public async Task<SubscriptionIndexViewModel> GetSubscriptionsAsync(string volunteerId, string? profileArea)
    {
        await EnsureDefaultSubscriptionAsync(volunteerId, profileArea);
        var subscriptions = await _alerts.ListSubscriptionsAsync(volunteerId);

        return new SubscriptionIndexViewModel
        {
            Subscriptions = subscriptions.Select(s => new SubscriptionItemViewModel
            {
                Id = s.Id,
                Area = s.Area,
                Municipality = s.Municipality,
                Label = AlertSubscriptionMatch.FormatLabel(s.Area, s.Municipality),
                IsEnabled = s.IsEnabled,
                Channel = s.Channel
            }).ToList()
        };
    }

    public async Task<SubscriptionResult> AddSubscriptionAsync(string volunteerId, AddSubscriptionViewModel model)
    {
        var districtsInProvince = NepalLocationCatalog.GetDistricts(model.Province);
        if (districtsInProvince.Count == 0
            || !AlertAreas.TryResolve(model.Area, out var area)
            || !districtsInProvince.Contains(area, StringComparer.OrdinalIgnoreCase))
        {
            return new SubscriptionResult(false, "Choose a district from the list.");
        }

        string municipality;
        if (string.IsNullOrWhiteSpace(model.Municipality))
        {
            municipality = string.Empty;
        }
        else if (!NepalLocationCatalog.TryCanonicalPath(
                     model.Province,
                     area,
                     model.Municipality,
                     out _,
                     out _,
                     out municipality))
        {
            return new SubscriptionResult(false, "Choose a municipality from the list, or leave it blank for the whole district.");
        }

        var existing = await _alerts.FindSubscriptionAsync(volunteerId, area, municipality);
        if (existing is not null)
        {
            var label = AlertSubscriptionMatch.FormatLabel(existing.Area, existing.Municipality);
            return new SubscriptionResult(false, $"You already watch {label}.");
        }

        var now = DateTime.UtcNow;
        await _alerts.AddSubscriptionAsync(new AlertSubscription
        {
            VolunteerId = volunteerId,
            Area = area,
            Municipality = municipality,
            Channel = AlertChannels.Email,
            IsEnabled = true,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = volunteerId,
            UpdatedBy = volunteerId
        });

        var watchLabel = AlertSubscriptionMatch.FormatLabel(area, municipality);
        _logger.LogInformation(
            "Volunteer {VolunteerId} added subscription for {Area}",
            volunteerId,
            watchLabel);

        return new SubscriptionResult(true, $"Now watching {watchLabel}.");
    }

    public async Task<SubscriptionResult> ToggleSubscriptionAsync(string volunteerId, int subscriptionId)
    {
        var subscription = await _alerts.GetSubscriptionByIdAsync(subscriptionId);
        if (subscription is null || subscription.VolunteerId != volunteerId)
        {
            return new SubscriptionResult(false, "Subscription not found.");
        }

        subscription.IsEnabled = !subscription.IsEnabled;
        subscription.UpdatedAt = DateTime.UtcNow;
        subscription.UpdatedBy = volunteerId;
        await _alerts.UpdateSubscriptionAsync(subscription);

        var label = AlertSubscriptionMatch.FormatLabel(subscription.Area, subscription.Municipality);
        var state = subscription.IsEnabled ? "on" : "off";
        _logger.LogInformation(
            "Volunteer {VolunteerId} turned {Area} {State}",
            volunteerId,
            label,
            state);

        return new SubscriptionResult(
            true,
            subscription.IsEnabled
                ? $"Alerts for {label} are on."
                : $"Alerts for {label} are off.");
    }

    public async Task<SubmitSightingViewModel?> GetSubmitSightingFormAsync(
        int caseId,
        string volunteerId,
        string? profileArea)
    {
        var details = await GetVolunteerCaseDetailsAsync(caseId, volunteerId, profileArea);
        if (details is null)
        {
            return null;
        }

        var nowLocal = DateTime.Now;
        return new SubmitSightingViewModel
        {
            CaseId = details.CaseId,
            PatientName = details.PatientName,
            SeenAt = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, nowLocal.Hour, nowLocal.Minute, 0)
        };
    }

    public async Task<SightingResult> SubmitSightingAsync(
        SubmitSightingViewModel model,
        string volunteerId,
        string? profileArea)
    {
        var details = await GetVolunteerCaseDetailsAsync(model.CaseId, volunteerId, profileArea);
        if (details is null)
        {
            return new SightingResult(false, "Case not found or not available in your watched areas.");
        }

        var seenAtUtc = ToUtc(model.SeenAt);
        if (seenAtUtc > DateTime.UtcNow.AddMinutes(5))
        {
            return new SightingResult(false, "Seen time cannot be in the future.");
        }

        string? photoUrl = null;
        if (model.PhotoFile is { Length: > 0 })
        {
            var saved = await _files.SaveAsync(model.PhotoFile, "sightings");
            if (!saved.Succeeded)
            {
                return new SightingResult(false, saved.Error!);
            }

            photoUrl = saved.Url;
        }

        if (!NepalLocationCatalog.TryCanonicalPath(
                model.Province,
                model.District,
                model.Municipality,
                out var province,
                out var district,
                out var municipality))
        {
            return new SightingResult(false, "Choose a valid province, district, and municipality.");
        }

        var detail = string.IsNullOrWhiteSpace(model.Location) ? null : model.Location.Trim();
        var queued = await _sightings.EnqueueAsync(new SightingEnqueueRequest(
            model.CaseId,
            volunteerId,
            province,
            district,
            municipality,
            detail,
            model.Description.Trim(),
            photoUrl,
            seenAtUtc,
            volunteerId));

        _logger.LogInformation(
            "Volunteer {VolunteerId} submitted sighting on case {CaseId}: {Succeeded}",
            volunteerId,
            model.CaseId,
            queued.Succeeded);

        return new SightingResult(queued.Succeeded, queued.Message, queued.SightingId);
    }

    public async Task<VolunteerSightingHistoryViewModel> ListMySightingsAsync(string volunteerId)
    {
        var sightings = await _cases.ListSightingsByReporterAsync(volunteerId);
        return new VolunteerSightingHistoryViewModel
        {
            Sightings = sightings.Select(s => new VolunteerSightingItemViewModel
            {
                Id = s.Id,
                CaseId = s.CaseId,
                PatientName = s.Case?.Patient?.Name ?? "Unknown",
                Location = SightingWorkflow.PlaceLabel(s),
                Description = s.Description,
                PhotoUrl = s.PhotoUrl,
                SeenAt = s.SeenAt,
                Status = s.Status,
                CaseIsOpen = s.Case is not null && s.Case.Status == CaseStatus.Active
            }).ToList()
        };
    }

    private async Task<IReadOnlyList<AlertSubscription>> ResolveWatchSubscriptionsAsync(
        string volunteerId,
        string? profileArea)
    {
        var subscriptions = await _alerts.ListSubscriptionsAsync(volunteerId);
        if (subscriptions.Count > 0)
        {
            // honor explicit disables — do not fall back to profile area
            return subscriptions
                .Where(s => s.IsEnabled && s.Area.Trim().Length > 0)
                .ToList();
        }

        var fallback = ResolveArea(profileArea);
        return string.Equals(fallback, AlertAreas.Unspecified, StringComparison.OrdinalIgnoreCase)
            ? []
            : [new AlertSubscription { Area = fallback, Municipality = string.Empty, IsEnabled = true }];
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
            LastSeenLocation = NepalLocationCatalog.FormatCase(missingCase),
            LastSeenTime = missingCase.LastSeenTime
        };
    }

    private static string ResolveArea(string? area) =>
        AlertAreas.TryResolve(area, out var district) ? district : AlertAreas.Unspecified;

    private static DateTime ToUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime()
        };

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
