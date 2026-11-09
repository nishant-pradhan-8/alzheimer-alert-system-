using alzheimer_alert_system.Models;
using alzheimer_alert_system.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Authority.Controllers;

[Area("Authority")]
[Authorize(Roles = AppRoles.Authority)]
public class AnalyticsController : Controller
{
    private readonly IAuthorityService _authority;

    public AnalyticsController(IAuthorityService authority)
    {
        _authority = authority;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = await _authority.GetAnalyticsAsync();
        return View(model);
    }
}
