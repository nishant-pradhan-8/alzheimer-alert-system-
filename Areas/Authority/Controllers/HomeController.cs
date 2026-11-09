using alzheimer_alert_system.Models;
using alzheimer_alert_system.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Authority.Controllers;

[Area("Authority")]
[Authorize(Roles = AppRoles.Authority)]
public class HomeController : Controller
{
    private readonly IAuthorityService _authority;

    public HomeController(IAuthorityService authority)
    {
        _authority = authority;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var dashboard = await _authority.GetDashboardAsync();
        return View(dashboard);
    }
}
