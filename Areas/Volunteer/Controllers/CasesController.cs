using System.Security.Claims;
using alzheimer_alert_system.Models;
using alzheimer_alert_system.Services;
using alzheimer_alert_system.ViewModels.Volunteer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Volunteer.Controllers;

[Area("Volunteer")]
[Authorize(Roles = AppRoles.Volunteer)]
public class CasesController : Controller
{
    private readonly IAlertService _alerts;
    private readonly UserManager<ApplicationUser> _users;

    public CasesController(IAlertService alerts, UserManager<ApplicationUser> users)
    {
        _alerts = alerts;
        _users = users;
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var (userId, area) = await CurrentVolunteerAsync();
        var details = await _alerts.GetVolunteerCaseDetailsAsync(id, userId, area);
        if (details is null)
        {
            return NotFound();
        }

        return View(details);
    }

    [HttpGet]
    public async Task<IActionResult> SubmitSighting(int id)
    {
        var (userId, area) = await CurrentVolunteerAsync();
        var form = await _alerts.GetSubmitSightingFormAsync(id, userId, area);
        if (form is null)
        {
            TempData["ErrorMessage"] = "Case not found or not available in your watched areas.";
            return RedirectToAction("Index", "Home");
        }

        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitSighting(SubmitSightingViewModel model)
    {
        var (userId, area) = await CurrentVolunteerAsync();

        if (!ModelState.IsValid)
        {
            await FillPatientNameAsync(model, userId, area);
            return View(model);
        }

        var result = await _alerts.SubmitSightingAsync(model, userId, area);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await FillPatientNameAsync(model, userId, area);
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = model.CaseId });
    }

    private async Task FillPatientNameAsync(SubmitSightingViewModel model, string userId, string? area)
    {
        var form = await _alerts.GetSubmitSightingFormAsync(model.CaseId, userId, area);
        if (form is not null)
        {
            model.PatientName = form.PatientName;
        }
    }

    private async Task<(string UserId, string? Area)> CurrentVolunteerAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Signed-in user id is missing.");
        var user = await _users.FindByIdAsync(userId);
        return (userId, user?.Area);
    }
}
