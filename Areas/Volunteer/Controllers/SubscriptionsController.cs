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
public class SubscriptionsController : Controller
{
    private readonly IAlertService _alerts;
    private readonly UserManager<ApplicationUser> _users;

    public SubscriptionsController(IAlertService alerts, UserManager<ApplicationUser> users)
    {
        _alerts = alerts;
        _users = users;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = RequireUserId();
        var user = await _users.FindByIdAsync(userId);
        return View(await _alerts.GetSubscriptionsAsync(userId, user?.Area));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add([Bind(Prefix = "AddForm")] AddSubscriptionViewModel model)
    {
        var userId = RequireUserId();
        var user = await _users.FindByIdAsync(userId);

        if (!ModelState.IsValid)
        {
            var page = await _alerts.GetSubscriptionsAsync(userId, user?.Area);
            page.AddForm = model;
            return View(nameof(Index), page);
        }

        var result = await _alerts.AddSubscriptionAsync(userId, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            var page = await _alerts.GetSubscriptionsAsync(userId, user?.Area);
            page.AddForm = model;
            return View(nameof(Index), page);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var result = await _alerts.ToggleSubscriptionAsync(RequireUserId(), id);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    private string RequireUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Signed-in user id is missing.");
}
