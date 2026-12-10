using alzheimer_alert_system.Helpers;
using alzheimer_alert_system.Models;
using alzheimer_alert_system.Repositories;
using alzheimer_alert_system.ViewModels;
using alzheimer_alert_system.ViewModels.Cases;
using alzheimer_alert_system.ViewModels.Public;

namespace alzheimer_alert_system.Services;

public class PublicService : IPublicService
{
    private const int LandingAlertCount = 3;

    private readonly IAlertRepository _alerts;
    private readonly ICaseRepository _cases;
    private readonly IFoundReportRepository _foundReports;
    private readonly IArticleRepository _articles;
    private readonly IFileStorage _files;
    private readonly ILogger<PublicService> _logger;

    public PublicService(
        IAlertRepository alerts,
        ICaseRepository cases,
        IFoundReportRepository foundReports,
        IArticleRepository articles,
        IFileStorage files,
        ILogger<PublicService> logger)
    {
        _alerts = alerts;
        _cases = cases;
        _foundReports = foundReports;
        _articles = articles;
        _files = files;
        _logger = logger;
    }

    public async Task<HomeLandingViewModel> GetLandingAsync()
    {
        var alerts = await _alerts.ListActiveAsync();

        return new HomeLandingViewModel
        {
            RecentAlerts = alerts.Take(LandingAlertCount).Select(ToAlertItem).ToList()
        };
    }

    public async Task<PublicAlertIndexViewModel> GetAlertsAsync(
        string? search,
        string? province,
        string? district,
        string? municipality)
    {
        var alerts = await _alerts.ListActiveAsync(search, province, district, municipality);

        return new PublicAlertIndexViewModel
        {
            Search = search?.Trim(),
            Province = province?.Trim(),
            District = district?.Trim(),
            Municipality = municipality?.Trim(),
            Alerts = alerts.Select(ToAlertItem).ToList()
        };
    }

    public async Task<PublicCaseDetailsViewModel?> GetCaseDetailsAsync(int caseId)
    {
        var alert = await _alerts.GetActiveByCaseIdAsync(caseId);
        if (alert?.Case?.Patient is null)
        {
            return null;
        }

        var missingCase = await _cases.GetByIdWithDetailsAsync(caseId);
        if (missingCase?.Patient is null || missingCase.Status != CaseStatus.Active)
        {
            return null;
        }

        var patient = missingCase.Patient;
        return new PublicCaseDetailsViewModel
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
                .Where(u => SightingWorkflow.IsPublicSafeTimelineMessage(u.Message))
                .OrderBy(u => u.CreatedAt)
                .Select(u => new CaseUpdateItemViewModel
                {
                    Message = u.Message,
                    CreatedAt = u.CreatedAt
                })
                .ToList(),
            // shortcut: only verified tips are public; pending stays with caregiver/authority/volunteer
            Sightings = missingCase.Sightings
                .Where(s => s.Status == SightingStatus.Verified)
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

    public async Task<PublicSubmitSightingViewModel?> GetSubmitSightingFormAsync(int caseId)
    {
        var details = await GetCaseDetailsAsync(caseId);
        if (details is null)
        {
            return null;
        }

        var nowLocal = DateTime.Now;
        return new PublicSubmitSightingViewModel
        {
            CaseId = details.CaseId,
            PatientName = details.PatientName,
            SeenAt = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, nowLocal.Hour, nowLocal.Minute, 0)
        };
    }

    public async Task<PublicActionResult> SubmitSightingAsync(PublicSubmitSightingViewModel model)
    {
        var details = await GetCaseDetailsAsync(model.CaseId);
        if (details is null)
        {
            return new PublicActionResult(false, "This alert is no longer active.");
        }

        var seenAtUtc = ToUtc(model.SeenAt);
        if (seenAtUtc > DateTime.UtcNow.AddMinutes(5))
        {
            return new PublicActionResult(false, "Seen time cannot be in the future.");
        }

        string? photoUrl = null;
        if (model.PhotoFile is { Length: > 0 })
        {
            var saved = await _files.SaveAsync(model.PhotoFile, "sightings");
            if (!saved.Succeeded)
            {
                return new PublicActionResult(false, saved.Error!);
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
            return new PublicActionResult(false, "Choose a valid province, district, and municipality.");
        }

        var now = DateTime.UtcNow;
        var detail = string.IsNullOrWhiteSpace(model.Location) ? null : model.Location.Trim();
        var sighting = new Sighting
        {
            CaseId = model.CaseId,
            ReporterId = null,
            Province = province,
            District = district,
            Municipality = municipality,
            Location = detail,
            Description = model.Description.Trim(),
            PhotoUrl = photoUrl,
            SeenAt = seenAtUtc,
            Status = SightingStatus.Pending,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = PublicActors.Anonymous,
            UpdatedBy = PublicActors.Anonymous
        };

        await _cases.AddSightingAsync(sighting);
        await _cases.AddUpdateAsync(
            SightingWorkflow.CreateUnverifiedTimelineEntry(
                model.CaseId,
                SightingWorkflow.PlaceLabel(sighting),
                PublicActors.Anonymous,
                now));

        _logger.LogInformation(
            "Anonymous public sighting {SightingId} submitted on case {CaseId}",
            sighting.Id,
            model.CaseId);

        return new PublicActionResult(
            true,
            "Thank you. Your sighting was posted as unverified for review.",
            sighting.Id);
    }

    public async Task<PublicActionResult> SubmitFoundReportAsync(PublicFoundReportViewModel model)
    {
        string? photoUrl = null;
        if (model.PhotoFile is { Length: > 0 })
        {
            var saved = await _files.SaveAsync(model.PhotoFile, "reports");
            if (!saved.Succeeded)
            {
                return new PublicActionResult(false, saved.Error!);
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
            return new PublicActionResult(false, "Choose a valid province, district, and municipality.");
        }

        var now = DateTime.UtcNow;
        var report = new FoundReport
        {
            ReporterId = null,
            ContactName = NormalizeOptional(model.ContactName),
            ContactPhone = NormalizeOptional(model.ContactPhone),
            Province = province,
            District = district,
            Municipality = municipality,
            Location = NormalizeOptional(model.Location),
            Description = model.Description.Trim(),
            PhotoUrl = photoUrl,
            Status = FoundReportStatus.Pending,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = PublicActors.Anonymous,
            UpdatedBy = PublicActors.Anonymous
        };

        await _foundReports.AddAsync(report);
        _logger.LogInformation("Anonymous found report {ReportId} submitted", report.Id);

        return new PublicActionResult(
            true,
            "Thank you. Your report was received. If this matches an active case, authorities will follow up.",
            report.Id);
    }

    public async Task<IReadOnlyList<PublicArticleListItemViewModel>> ListPublishedArticlesAsync()
    {
        var articles = await _articles.ListPublishedAsync();
        return articles.Select(a => new PublicArticleListItemViewModel
        {
            Id = a.Id,
            Title = a.Title,
            PublishedAt = a.PublishedAt!.Value,
            Excerpt = Excerpt(a.Content)
        }).ToList();
    }

    public async Task<PublicArticleDetailsViewModel?> GetPublishedArticleAsync(int id)
    {
        var article = await _articles.GetPublishedByIdAsync(id);
        if (article is null)
        {
            return null;
        }

        return new PublicArticleDetailsViewModel
        {
            Id = article.Id,
            Title = article.Title,
            Content = article.Content,
            PublishedAt = article.PublishedAt!.Value
        };
    }

    public PublicContactsViewModel GetEmergencyContacts() =>
        new() { Contacts = PublicEmergencyContacts.All };

    private static PublicAlertListItemViewModel ToAlertItem(Alert alert)
    {
        var missingCase = alert.Case!;
        var patient = missingCase.Patient!;
        return new PublicAlertListItemViewModel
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

    private static string Excerpt(string content)
    {
        var trimmed = content.Trim();
        return trimmed.Length <= 160 ? trimmed : trimmed[..157].TrimEnd() + "…";
    }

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
