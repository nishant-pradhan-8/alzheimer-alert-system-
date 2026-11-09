using alzheimer_alert_system.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Authority.Controllers;

[Area("Authority")]
[Authorize(Roles = AppRoles.Authority)]
public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
