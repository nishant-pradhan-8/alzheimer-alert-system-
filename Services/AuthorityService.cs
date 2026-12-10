using alzheimer_alert_system.Helpers;
using alzheimer_alert_system.Models;
using alzheimer_alert_system.Repositories;
using alzheimer_alert_system.ViewModels.Authority;
using alzheimer_alert_system.ViewModels.Cases;
using Microsoft.AspNetCore.Identity;

namespace alzheimer_alert_system.Services;

public class AuthorityService : IAuthorityService
{
    private readonly ICaseRepository _cases;
    private readonly IFoundReportRepository _foundReports;
    private readonly IAlertService _alerts;
    private readonly IAlertRepository _alertRepo;
    private readonly UserManager<ApplicationUser> _users;
    private readonly ILogger<AuthorityService> _logger;

    public AuthorityService(
        ICaseRepository cases,
        IFoundReportRepository foundReports,
        IAlertService alerts,
        IAlertRepository alertRepo,
        UserManager<ApplicationUser> users,
        ILogger<AuthorityService> logger)
    {
        _cases = cases;
        _foundReports = foundReports;
        _alerts = alerts;
        _alertRepo = alertRepo;
        _users = users;
        _logger = logger;
    }

    public async Task<AuthorityDashboardViewModel> GetDashboardAsync()
    {
        var pending = await _cases.ListPendingAsync();
        var pendingSightings = await _cases.ListPendingSightingsAsync();
        var pendingTips = await _foundReports.ListPendingAsync();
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
            PendingSightings = pendingSightings.Count,
            PendingFoundReports = pendingTips.Count,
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
            LastSeenLocation = NepalLocationCatalog.FormatCase(missingCase),
            LastSeenTime = missingCase.LastSeenTime,
            Clothing = missingCase.Clothing,
            CreatedAt = missingCase.CreatedAt,
            CaregiverArea = missingCase.LastSeenDistrict,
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
            await _alerts.CreateForCaseAsync(
                missingCase.Id,
                missingCase.LastSeenDistrict,
                $"{missingCase.Patient.Name} was reported missing near {NepalLocationCatalog.FormatCase(missingCase)}.",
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
            PhotoUrl = s.PhotoUrl ?? s.Case?.Patient?.PhotoUrl,
            Location = SightingWorkflow.PlaceLabel(s),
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
            Location = SightingWorkflow.PlaceLabel(sighting),
            Description = sighting.Description,
            PhotoUrl = sighting.PhotoUrl,
            SeenAt = sighting.SeenAt,
            Status = sighting.Status,
            CanDecide = sighting.Status == SightingStatus.Pending,
            RejectForm = new RejectSightingViewModel
            {
                SightingId = sighting.Id,
                CaseId = sighting.CaseId
            }
        };
    }

    public async Task<AuthorityActionResult> VerifySightingAsync(int id, string actorId)
    {
        var sighting = await _cases.GetSightingByIdAsync(id);
        if (sighting is null)
        {
            return new AuthorityActionResult(false, "Sighting not found.");
        }

        if (!SightingWorkflow.TryDecide(
                sighting,
                SightingStatus.Verified,
                actorId,
                "Authority",
                rejectReason: null,
                DateTime.UtcNow,
                out var timelineEntry,
                out var error))
        {
            return new AuthorityActionResult(false, error, sighting.CaseId);
        }

        await _cases.UpdateSightingAsync(sighting);
        await _cases.AddUpdateAsync(timelineEntry!);

        _logger.LogInformation("Authority {ActorId} verified sighting {SightingId}", actorId, id);
        return new AuthorityActionResult(true, "Sighting verified.", sighting.CaseId);
    }

    public async Task<AuthorityActionResult> RejectSightingAsync(RejectSightingViewModel model, string actorId)
    {
        var sighting = await _cases.GetSightingByIdAsync(model.SightingId);
        if (sighting is null)
        {
            return new AuthorityActionResult(false, "Sighting not found.");
        }

        if (!SightingWorkflow.TryDecide(
                sighting,
                SightingStatus.Rejected,
                actorId,
                "Authority",
                model.Reason,
                DateTime.UtcNow,
                out var timelineEntry,
                out var error))
        {
            return new AuthorityActionResult(false, error, sighting.CaseId);
        }

        await _cases.UpdateSightingAsync(sighting);
        await _cases.AddUpdateAsync(timelineEntry!);

        _logger.LogInformation("Authority {ActorId} rejected sighting {SightingId}", actorId, model.SightingId);
        return new AuthorityActionResult(true, "Sighting rejected.", sighting.CaseId);
    }

    public async Task<IReadOnlyList<FoundReportListItemViewModel>> ListPendingFoundReportsAsync()
    {
        var reports = await _foundReports.ListPendingAsync();
        return reports.Select(MapFoundReportListItem).ToList();
    }

    public async Task<FoundReportDetailsViewModel?> GetFoundReportAsync(int id)
    {
        var report = await _foundReports.GetByIdAsync(id);
        if (report is null)
        {
            return null;
        }

        return new FoundReportDetailsViewModel
        {
            Id = report.Id,
            Location = NepalLocationCatalog.Format(
                report.Province,
                report.District,
                report.Municipality,
                report.Location),
            Description = report.Description,
            PhotoUrl = report.PhotoUrl,
            ContactName = report.ContactName,
            ContactPhone = report.ContactPhone,
            Status = report.Status,
            CreatedAt = report.CreatedAt,
            CanClose = report.Status == FoundReportStatus.Pending
        };
    }

    public async Task<AuthorityActionResult> CloseFoundReportAsync(int id, string actorId)
    {
        var report = await _foundReports.GetByIdAsync(id);
        if (report is null)
        {
            return new AuthorityActionResult(false, "Found report not found.");
        }

        if (report.Status != FoundReportStatus.Pending)
        {
            return new AuthorityActionResult(false, "Only pending found reports can be closed.");
        }

        var now = DateTime.UtcNow;
        report.Status = FoundReportStatus.Closed;
        report.UpdatedAt = now;
        report.UpdatedBy = actorId;
        await _foundReports.UpdateAsync(report);

        _logger.LogInformation("Authority {ActorId} closed found report {ReportId}", actorId, id);
        return new AuthorityActionResult(true, "Found report marked closed.");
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
                PhotoUrl = c.Patient?.PhotoUrl,
                Status = c.Status,
                LastSeenLocation = NepalLocationCatalog.FormatCase(c),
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
            LastSeenLocation = NepalLocationCatalog.FormatCase(missingCase),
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
                    Location = SightingWorkflow.PlaceLabel(s),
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

    private async Task<IReadOnlyList<PendingReportListItemViewModel>> MapPendingItemsAsync(
        IReadOnlyList<MissingCase> pending)
    {
        var items = new List<PendingReportListItemViewModel>(pending.Count);
        foreach (var c in pending)
        {
            items.Add(new PendingReportListItemViewModel
            {
                Id = c.Id,
                PatientName = c.Patient?.Name ?? "Unknown",
                PhotoUrl = c.Patient?.PhotoUrl,
                LastSeenLocation = NepalLocationCatalog.FormatCase(c),
                LastSeenTime = c.LastSeenTime,
                CreatedAt = c.CreatedAt,
                CaregiverArea = AlertAreas.TryResolve(c.LastSeenDistrict, out var district)
                    ? district
                    : c.LastSeenDistrict
            });
        }

        return items;
    }

    private static FoundReportListItemViewModel MapFoundReportListItem(FoundReport report)
    {
        var preview = report.Description.Trim();
        if (preview.Length > 120)
        {
            preview = preview[..117] + "...";
        }

        return new FoundReportListItemViewModel
        {
            Id = report.Id,
            Location = NepalLocationCatalog.Format(
                report.Province,
                report.District,
                report.Municipality,
                report.Location),
            PhotoUrl = report.PhotoUrl,
            DescriptionPreview = preview,
            CreatedAt = report.CreatedAt
        };
    }
}
