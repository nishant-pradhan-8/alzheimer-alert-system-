using alzheimer_alert_system.Models;
using alzheimer_alert_system.Repositories;
using alzheimer_alert_system.ViewModels.Authority;
using alzheimer_alert_system.ViewModels.Cases;
using Microsoft.AspNetCore.Identity;

namespace alzheimer_alert_system.Services;

public class AuthorityService : IAuthorityService
{
    private readonly ICaseRepository _cases;
    private readonly IAlertService _alerts;
    private readonly IAlertRepository _alertRepo;
    private readonly UserManager<ApplicationUser> _users;
    private readonly ILogger<AuthorityService> _logger;

    public AuthorityService(
        ICaseRepository cases,
        IAlertService alerts,
        IAlertRepository alertRepo,
        UserManager<ApplicationUser> users,
        ILogger<AuthorityService> logger)
    {
        _cases = cases;
        _alerts = alerts;
        _alertRepo = alertRepo;
        _users = users;
        _logger = logger;
    }

    public async Task<AuthorityDashboardViewModel> GetDashboardAsync()
    {
        var pending = await _cases.ListPendingAsync();
        var found = await _cases.ListFoundAsync();
        double? avgHours = null;
        if (found.Count > 0)
        {
            avgHours = found.Average(c => (c.UpdatedAt - c.CreatedAt).TotalHours);
        }

        return new AuthorityDashboardViewModel
        {
            ActiveCases = await _cases.CountByStatusAsync(CaseStatus.Active),
            FoundCases = found.Count,
            TotalSightings = await _cases.CountSightingsAsync(),
            AverageHoursToFind = avgHours,
            PendingReports = pending.Count,
            RecentPending = await MapPendingItemsAsync(pending.Take(5).ToList())
        };
    }

    public async Task<IReadOnlyList<PendingReportListItemViewModel>> ListPendingReportsAsync()
    {
        var pending = await _cases.ListPendingAsync();
        return await MapPendingItemsAsync(pending);
    }

    public async Task<PendingReportDetailsViewModel?> GetPendingReportAsync(int id)
    {
        var missingCase = await _cases.GetByIdWithDetailsAsync(id);
        if (missingCase?.Patient is null)
        {
            return null;
        }

        var caregiver = await _users.FindByIdAsync(missingCase.Patient.CaregiverId);
        var patient = missingCase.Patient;

        return new PendingReportDetailsViewModel
        {
            Id = missingCase.Id,
            PatientName = patient.Name,
            PatientAge = patient.Age,
            PatientGender = patient.Gender,
            PhotoUrl = patient.PhotoUrl,
            MedicalNotes = patient.MedicalNotes,
            FamiliarPlaces = patient.FamiliarPlaces,
            EmergencyContact = patient.EmergencyContact,
            Status = missingCase.Status,
            LastSeenLocation = missingCase.LastSeenLocation,
            LastSeenTime = missingCase.LastSeenTime,
            Clothing = missingCase.Clothing,
            CreatedAt = missingCase.CreatedAt,
            CaregiverArea = caregiver?.Area,
            CanDecide = missingCase.Status == CaseStatus.Pending,
            RejectForm = new RejectReportViewModel { CaseId = missingCase.Id },
            Timeline = missingCase.Updates
                .OrderBy(u => u.CreatedAt)
                .Select(u => new CaseUpdateItemViewModel
                {
                    Message = u.Message,
                    CreatedAt = u.CreatedAt
                })
                .ToList()
        };
    }

    public async Task<AuthorityActionResult> ApproveReportAsync(int id, string actorId)
    {
        var missingCase = await _cases.GetByIdWithDetailsAsync(id);
        if (missingCase?.Patient is null)
        {
            return new AuthorityActionResult(false, "Report not found.");
        }

        if (missingCase.Status != CaseStatus.Pending)
        {
            return new AuthorityActionResult(false, "Only pending reports can be approved.", missingCase.Id);
        }

        var now = DateTime.UtcNow;
        missingCase.Status = CaseStatus.Active;
        missingCase.UpdatedAt = now;
        missingCase.UpdatedBy = actorId;
        await _cases.UpdateAsync(missingCase);

        await _cases.AddUpdateAsync(new CaseUpdate
        {
            CaseId = missingCase.Id,
            Message = "Authority approved this missing person report. Alert released.",
            CreatedBy = actorId,
            CreatedAt = now
        });

        if (!await _alertRepo.AnyForCaseAsync(missingCase.Id))
        {
            var caregiver = await _users.FindByIdAsync(missingCase.Patient.CaregiverId);
            var area = caregiver?.Area;
            await _alerts.CreateForCaseAsync(
                missingCase.Id,
                area ?? AlertAreas.Unspecified,
                $"{missingCase.Patient.Name} was reported missing near {missingCase.LastSeenLocation}.",
                actorId);
        }

        _logger.LogInformation("Authority {ActorId} approved case {CaseId}", actorId, missingCase.Id);
        return new AuthorityActionResult(true, "Report approved. Alert is now active.", missingCase.Id);
    }

    public async Task<AuthorityActionResult> RejectReportAsync(RejectReportViewModel model, string actorId)
    {
        var reason = model.Reason.Trim();
        if (reason.Length == 0)
        {
            return new AuthorityActionResult(false, "Explain why this report is being rejected.");
        }

        var missingCase = await _cases.GetByIdWithDetailsAsync(model.CaseId);
        if (missingCase is null)
        {
            return new AuthorityActionResult(false, "Report not found.");
        }

        if (missingCase.Status != CaseStatus.Pending)
        {
            return new AuthorityActionResult(false, "Only pending reports can be rejected.", missingCase.Id);
        }

        var now = DateTime.UtcNow;
        missingCase.Status = CaseStatus.Closed;
        missingCase.UpdatedAt = now;
        missingCase.UpdatedBy = actorId;
        await _cases.UpdateAsync(missingCase);

        await _cases.AddUpdateAsync(new CaseUpdate
        {
            CaseId = missingCase.Id,
            Message = $"Authority rejected this report: {reason}",
            CreatedBy = actorId,
            CreatedAt = now
        });

        _logger.LogInformation("Authority {ActorId} rejected case {CaseId}", actorId, missingCase.Id);
        return new AuthorityActionResult(true, "Report rejected and closed.", missingCase.Id);
    }

    public async Task<IReadOnlyList<PendingSightingListItemViewModel>> ListPendingSightingsAsync()
    {
        var sightings = await _cases.ListPendingSightingsAsync();
        return sightings.Select(s => new PendingSightingListItemViewModel
        {
            Id = s.Id,
            CaseId = s.CaseId,
            PatientName = s.Case?.Patient?.Name ?? "Unknown",
            Location = s.Location,
            SeenAt = s.SeenAt,
            CreatedAt = s.CreatedAt
        }).ToList();
    }

    public async Task<PendingSightingDetailsViewModel?> GetPendingSightingAsync(int id)
    {
        var sighting = await _cases.GetSightingByIdAsync(id);
        if (sighting is null)
        {
            return null;
        }

        var missingCase = await _cases.GetByIdWithDetailsAsync(sighting.CaseId);
        if (missingCase?.Patient is null)
        {
            return null;
        }

        return new PendingSightingDetailsViewModel
        {
            Id = sighting.Id,
            CaseId = sighting.CaseId,
            PatientName = missingCase.Patient.Name,
            CaseStatus = missingCase.Status,
            Location = sighting.Location,
            Description = sighting.Description,
            PhotoUrl = sighting.PhotoUrl,
            SeenAt = sighting.SeenAt,
            Status = sighting.Status,
            CanDecide = sighting.Status == SightingStatus.Pending,
            RejectForm = new RejectSightingViewModel { SightingId = sighting.Id }
        };
    }

    public async Task<AuthorityActionResult> VerifySightingAsync(int id, string actorId)
    {
        var sighting = await _cases.GetSightingByIdAsync(id);
        if (sighting is null)
        {
            return new AuthorityActionResult(false, "Sighting not found.");
        }

        if (sighting.Status != SightingStatus.Pending)
        {
            return new AuthorityActionResult(false, "Only pending sightings can be verified.", sighting.CaseId);
        }

        var now = DateTime.UtcNow;
        sighting.Status = SightingStatus.Verified;
        sighting.UpdatedAt = now;
        sighting.UpdatedBy = actorId;
        await _cases.UpdateSightingAsync(sighting);

        await _cases.AddUpdateAsync(new CaseUpdate
        {
            CaseId = sighting.CaseId,
            Message = $"Authority verified sighting at {sighting.Location}.",
            CreatedBy = actorId,
            CreatedAt = now
        });

        _logger.LogInformation("Authority {ActorId} verified sighting {SightingId}", actorId, id);
        return new AuthorityActionResult(true, "Sighting verified.", sighting.CaseId);
    }

    public async Task<AuthorityActionResult> RejectSightingAsync(RejectSightingViewModel model, string actorId)
    {
        var reason = model.Reason.Trim();
        if (reason.Length == 0)
        {
            return new AuthorityActionResult(false, "Explain why this sighting is being rejected.");
        }

        var sighting = await _cases.GetSightingByIdAsync(model.SightingId);
        if (sighting is null)
        {
            return new AuthorityActionResult(false, "Sighting not found.");
        }

        if (sighting.Status != SightingStatus.Pending)
        {
            return new AuthorityActionResult(false, "Only pending sightings can be rejected.", sighting.CaseId);
        }

        var now = DateTime.UtcNow;
        sighting.Status = SightingStatus.Rejected;
        sighting.UpdatedAt = now;
        sighting.UpdatedBy = actorId;
        await _cases.UpdateSightingAsync(sighting);

        await _cases.AddUpdateAsync(new CaseUpdate
        {
            CaseId = sighting.CaseId,
            Message = $"Authority rejected sighting at {sighting.Location}: {reason}",
            CreatedBy = actorId,
            CreatedAt = now
        });

        _logger.LogInformation("Authority {ActorId} rejected sighting {SightingId}", actorId, model.SightingId);
        return new AuthorityActionResult(true, "Sighting rejected.", sighting.CaseId);
    }

    public async Task<AuthorityCaseIndexViewModel> ListCasesAsync(CaseStatus? status)
    {
        var cases = await _cases.ListAllAsync(status);
        return new AuthorityCaseIndexViewModel
        {
            StatusFilter = status,
            Cases = cases.Select(c => new AuthorityCaseListItemViewModel
            {
                Id = c.Id,
                PatientName = c.Patient?.Name ?? "Unknown",
                Status = c.Status,
                LastSeenLocation = c.LastSeenLocation,
                LastSeenTime = c.LastSeenTime,
                UpdatedAt = c.UpdatedAt
            }).ToList()
        };
    }

    public async Task<AuthorityCaseDetailsViewModel?> GetCaseAsync(int id)
    {
        var missingCase = await _cases.GetByIdWithDetailsAsync(id);
        if (missingCase?.Patient is null)
        {
            return null;
        }

        var caregiver = await _users.FindByIdAsync(missingCase.Patient.CaregiverId);
        var patient = missingCase.Patient;

        return new AuthorityCaseDetailsViewModel
        {
            Id = missingCase.Id,
            PatientName = patient.Name,
            PatientAge = patient.Age,
            PatientGender = patient.Gender,
            PhotoUrl = patient.PhotoUrl,
            MedicalNotes = patient.MedicalNotes,
            FamiliarPlaces = patient.FamiliarPlaces,
            EmergencyContact = patient.EmergencyContact,
            Status = missingCase.Status,
            LastSeenLocation = missingCase.LastSeenLocation,
            LastSeenTime = missingCase.LastSeenTime,
            Clothing = missingCase.Clothing,
            CreatedAt = missingCase.CreatedAt,
            UpdatedAt = missingCase.UpdatedAt,
            CaregiverArea = caregiver?.Area,
            CanClose = missingCase.Status is CaseStatus.Active or CaseStatus.Found,
            CanReopen = missingCase.Status == CaseStatus.Closed,
            IsPendingReview = missingCase.Status == CaseStatus.Pending,
            NoteForm = new CaseNoteViewModel { CaseId = missingCase.Id },
            CloseForm = new CaseNoteViewModel { CaseId = missingCase.Id },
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
                .ToList(),
            Timeline = missingCase.Updates
                .OrderBy(u => u.CreatedAt)
                .Select(u => new CaseUpdateItemViewModel
                {
                    Message = u.Message,
                    CreatedAt = u.CreatedAt
                })
                .ToList()
        };
    }

    public async Task<AuthorityActionResult> AddCaseNoteAsync(CaseNoteViewModel model, string actorId)
    {
        var message = model.Message.Trim();
        if (message.Length == 0)
        {
            return new AuthorityActionResult(false, "Enter a note.");
        }

        var missingCase = await _cases.GetByIdWithDetailsAsync(model.CaseId);
        if (missingCase is null)
        {
            return new AuthorityActionResult(false, "Case not found.");
        }

        var now = DateTime.UtcNow;
        missingCase.UpdatedAt = now;
        missingCase.UpdatedBy = actorId;
        await _cases.UpdateAsync(missingCase);

        await _cases.AddUpdateAsync(new CaseUpdate
        {
            CaseId = missingCase.Id,
            Message = message,
            CreatedBy = actorId,
            CreatedAt = now
        });

        _logger.LogInformation("Authority {ActorId} added note on case {CaseId}", actorId, missingCase.Id);
        return new AuthorityActionResult(true, "Note added to the case timeline.", missingCase.Id);
    }

    public async Task<AuthorityActionResult> CloseCaseAsync(CaseNoteViewModel model, string actorId)
    {
        var message = model.Message.Trim();
        if (message.Length == 0)
        {
            return new AuthorityActionResult(false, "Enter a closing note.");
        }

        var missingCase = await _cases.GetByIdWithDetailsAsync(model.CaseId);
        if (missingCase is null)
        {
            return new AuthorityActionResult(false, "Case not found.");
        }

        if (missingCase.Status is not (CaseStatus.Active or CaseStatus.Found))
        {
            return new AuthorityActionResult(false, "Only active or found cases can be closed.", missingCase.Id);
        }

        var now = DateTime.UtcNow;
        missingCase.Status = CaseStatus.Closed;
        missingCase.UpdatedAt = now;
        missingCase.UpdatedBy = actorId;
        await _cases.UpdateAsync(missingCase);

        await _cases.AddUpdateAsync(new CaseUpdate
        {
            CaseId = missingCase.Id,
            Message = $"Authority closed this case: {message}",
            CreatedBy = actorId,
            CreatedAt = now
        });

        _logger.LogInformation("Authority {ActorId} closed case {CaseId}", actorId, missingCase.Id);
        return new AuthorityActionResult(true, "Case closed.", missingCase.Id);
    }

    public async Task<AuthorityActionResult> ReopenCaseAsync(int id, string actorId)
    {
        var missingCase = await _cases.GetByIdWithDetailsAsync(id);
        if (missingCase is null)
        {
            return new AuthorityActionResult(false, "Case not found.");
        }

        if (missingCase.Status != CaseStatus.Closed)
        {
            return new AuthorityActionResult(false, "Only closed cases can be reopened.", missingCase.Id);
        }

        var now = DateTime.UtcNow;
        missingCase.Status = CaseStatus.Active;
        missingCase.UpdatedAt = now;
        missingCase.UpdatedBy = actorId;
        await _cases.UpdateAsync(missingCase);

        await _cases.AddUpdateAsync(new CaseUpdate
        {
            CaseId = missingCase.Id,
            Message = "Authority reopened this case.",
            CreatedBy = actorId,
            CreatedAt = now
        });

        _logger.LogInformation("Authority {ActorId} reopened case {CaseId}", actorId, missingCase.Id);
        return new AuthorityActionResult(true, "Case reopened as active.", missingCase.Id);
    }

    public async Task<AnalyticsViewModel> GetAnalyticsAsync()
    {
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11);
        var cases = await _cases.ListCreatedSinceAsync(monthStart);

        var byMonth = new List<MonthCountViewModel>(12);
        for (var i = 0; i < 12; i++)
        {
            var cursor = monthStart.AddMonths(i);
            byMonth.Add(new MonthCountViewModel
            {
                Year = cursor.Year,
                Month = cursor.Month,
                Label = cursor.ToString("MMM yyyy"),
                Count = cases.Count(c => c.CreatedAt.Year == cursor.Year && c.CreatedAt.Month == cursor.Month)
            });
        }

        var areaCache = new Dictionary<string, string>(StringComparer.Ordinal);
        var areaCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var missingCase in cases)
        {
            var caregiverId = missingCase.Patient?.CaregiverId;
            string area;
            if (string.IsNullOrWhiteSpace(caregiverId))
            {
                area = AlertAreas.Unspecified;
            }
            else if (!areaCache.TryGetValue(caregiverId, out area!))
            {
                var caregiver = await _users.FindByIdAsync(caregiverId);
                area = string.IsNullOrWhiteSpace(caregiver?.Area)
                    ? AlertAreas.Unspecified
                    : caregiver.Area.Trim();
                areaCache[caregiverId] = area;
            }

            areaCounts[area] = areaCounts.GetValueOrDefault(area) + 1;
        }

        return new AnalyticsViewModel
        {
            CasesByMonth = byMonth,
            CasesByArea = areaCounts
                .OrderByDescending(kv => kv.Value)
                .ThenBy(kv => kv.Key, StringComparer.OrdinalIgnoreCase)
                .Select(kv => new AreaCountViewModel { Area = kv.Key, Count = kv.Value })
                .ToList()
        };
    }

    private async Task<IReadOnlyList<PendingReportListItemViewModel>> MapPendingItemsAsync(
        IReadOnlyList<MissingCase> pending)
    {
        var items = new List<PendingReportListItemViewModel>(pending.Count);
        foreach (var c in pending)
        {
            string? area = null;
            if (c.Patient is not null)
            {
                var caregiver = await _users.FindByIdAsync(c.Patient.CaregiverId);
                area = caregiver?.Area;
            }

            items.Add(new PendingReportListItemViewModel
            {
                Id = c.Id,
                PatientName = c.Patient?.Name ?? "Unknown",
                LastSeenLocation = c.LastSeenLocation,
                LastSeenTime = c.LastSeenTime,
                CreatedAt = c.CreatedAt,
                CaregiverArea = area
            });
        }

        return items;
    }
}
