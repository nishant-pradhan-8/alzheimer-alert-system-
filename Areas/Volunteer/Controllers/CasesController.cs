using System.Security.Claims;
using alzheimer_alert_system.Models;
using alzheimer_alert_system.Services;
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
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Signed-in user id is missing.");

        var user = await _users.FindByIdAsync(userId);
        var details = await _alerts.GetVolunteerCaseDetailsAsync(id, userId, user?.Area);
        if (details is null)
        {
            return NotFound();
        }

        return View(details);
    }
}
