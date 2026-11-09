using System.Security.Claims;
using alzheimer_alert_system.Models;
using alzheimer_alert_system.Services;
using alzheimer_alert_system.ViewModels.Authority;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Authority.Controllers;

[Area("Authority")]
[Authorize(Roles = AppRoles.Authority)]
public class SightingsController : Controller
{
    private readonly IAuthorityService _authority;

    public SightingsController(IAuthorityService authority)
    {
        _authority = authority;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var sightings = await _authority.ListPendingSightingsAsync();
        return View(sightings);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var details = await _authority.GetPendingSightingAsync(id);
        if (details is null)
        {
            TempData["ErrorMessage"] = "Sighting not found.";
            return RedirectToAction(nameof(Index));
        }

        return View(details);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Verify(int id)
    {
        var result = await _authority.VerifySightingAsync(id, RequireUserId());
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;

        if (!result.Succeeded)
        {
            return RedirectToAction(nameof(Details), new { id });
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(RejectSightingViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var details = await _authority.GetPendingSightingAsync(model.SightingId);
            if (details is null)
            {
                TempData["ErrorMessage"] = "Sighting not found.";
                return RedirectToAction(nameof(Index));
            }

            details.RejectForm = model;
            return View(nameof(Details), details);
        }

        var result = await _authority.RejectSightingAsync(model, RequireUserId());
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;

        if (!result.Succeeded)
        {
            return RedirectToAction(nameof(Details), new { id = model.SightingId });
        }

        return RedirectToAction(nameof(Index));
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
