using System.Security.Claims;
using alzheimer_alert_system.Models;
using alzheimer_alert_system.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Authority.Controllers;

[Area("Authority")]
[Authorize(Roles = AppRoles.Authority)]
public class FoundReportsController : Controller
{
    private readonly IAuthorityService _authority;

    public FoundReportsController(IAuthorityService authority)
    {
        _authority = authority;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var reports = await _authority.ListPendingFoundReportsAsync();
        return View(reports);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var details = await _authority.GetFoundReportAsync(id);
        if (details is null)
        {
            TempData["ErrorMessage"] = "Found report not found.";
            return RedirectToAction(nameof(Index));
        }

        return View(details);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Close(int id)
    {
        var result = await _authority.CloseFoundReportAsync(id, RequireUserId());
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;

        if (!result.Succeeded)
        {
            return RedirectToAction(nameof(Details), new { id });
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
