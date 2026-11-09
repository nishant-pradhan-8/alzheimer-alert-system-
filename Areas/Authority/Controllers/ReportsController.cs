using System.Security.Claims;
using alzheimer_alert_system.Models;
using alzheimer_alert_system.Services;
using alzheimer_alert_system.ViewModels.Authority;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Authority.Controllers;

[Area("Authority")]
[Authorize(Roles = AppRoles.Authority)]
public class ReportsController : Controller
{
    private readonly IAuthorityService _authority;

    public ReportsController(IAuthorityService authority)
    {
        _authority = authority;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var reports = await _authority.ListPendingReportsAsync();
        return View(reports);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var details = await _authority.GetPendingReportAsync(id);
        if (details is null)
        {
            TempData["ErrorMessage"] = "Report not found.";
            return RedirectToAction(nameof(Index));
        }

        return View(details);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await _authority.ApproveReportAsync(id, RequireUserId());
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;

        if (!result.Succeeded)
        {
            return RedirectToAction(nameof(Details), new { id });
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(RejectReportViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var details = await _authority.GetPendingReportAsync(model.CaseId);
            if (details is null)
            {
                TempData["ErrorMessage"] = "Report not found.";
                return RedirectToAction(nameof(Index));
            }

            details.RejectForm = model;
            return View(nameof(Details), details);
        }

        var result = await _authority.RejectReportAsync(model, RequireUserId());
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;

        if (!result.Succeeded)
        {
            return RedirectToAction(nameof(Details), new { id = model.CaseId });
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
