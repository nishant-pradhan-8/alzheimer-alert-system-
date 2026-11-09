using System.Security.Claims;
using alzheimer_alert_system.Models;
using alzheimer_alert_system.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Volunteer.Controllers;

[Area("Volunteer")]
[Authorize(Roles = AppRoles.Volunteer)]
public class HomeController : Controller
{
    private readonly IAlertService _alerts;
    private readonly UserManager<ApplicationUser> _users;

    public HomeController(IAlertService alerts, UserManager<ApplicationUser> users)
    {
        _alerts = alerts;
        _users = users;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Signed-in user id is missing.");

        var user = await _users.FindByIdAsync(userId);
        var dashboard = await _alerts.GetDashboardAsync(userId, user?.Area);
        return View(dashboard);
    }
}
