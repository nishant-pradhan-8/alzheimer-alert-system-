using System.Security.Claims;
using alzheimer_alert_system.Models;
using alzheimer_alert_system.Services;
using alzheimer_alert_system.ViewModels.Cases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Caregiver.Controllers;

[Area("Caregiver")]
[Authorize(Roles = AppRoles.Caregiver)]
public class CasesController : Controller
{
    private readonly ICaseService _cases;

    public CasesController(ICaseService cases)
    {
        _cases = cases;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cases = await _cases.ListOpenForCaregiverAsync(RequireUserId());
        return View(new CaseIndexViewModel { Cases = cases });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var details = await _cases.GetDetailsAsync(id, RequireUserId());
        if (details is null)
        {
            TempData["ErrorMessage"] = "Case not found.";
            return RedirectToAction(nameof(Index));
        }

        return View(details);
    }

    [HttpGet]
    public async Task<IActionResult> ReportMissing(int patientId)
    {
        var form = await _cases.GetReportFormAsync(patientId, RequireUserId());
        if (form is null)
        {
            TempData["ErrorMessage"] = "Patient not found, or an open missing case already exists.";
            return RedirectToAction("Details", "Patients", new { id = patientId });
        }

        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportMissing(ReportMissingViewModel model)
    {
        var caregiverId = RequireUserId();

        if (!ModelState.IsValid)
        {
            await FillPatientNameAsync(model, caregiverId);
            return View(model);
        }

        var result = await _cases.ReportMissingAsync(model, caregiverId);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await FillPatientNameAsync(model, caregiverId);
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = result.CaseId });
    }

    private async Task FillPatientNameAsync(ReportMissingViewModel model, string caregiverId)
    {
        var form = await _cases.GetReportFormAsync(model.PatientId, caregiverId);
        if (form is not null)
        {
            model.PatientName = form.PatientName;
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkFound(int id)
    {
        var result = await _cases.MarkFoundAsync(id, RequireUserId());
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;

        if (!result.Succeeded)
        {
            return RedirectToAction(nameof(Details), new { id });
        }

        return RedirectToAction(nameof(Details), new { id = result.CaseId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerifySighting(int caseId, int sightingId)
    {
        var result = await _cases.VerifySightingAsync(caseId, sightingId, RequireUserId());
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = caseId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectSighting(RejectSightingViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Explain why this sighting is being rejected.";
            return RedirectToAction(nameof(Details), new { id = model.CaseId });
        }

        var result = await _cases.RejectSightingAsync(model, RequireUserId());
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = model.CaseId });
    }

    private string RequireUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            throw new InvalidOperationException("Signed-in user id is missing.");
        }

        return userId;
    }
}
