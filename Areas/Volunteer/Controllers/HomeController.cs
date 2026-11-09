using alzheimer_alert_system.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Volunteer.Controllers;

[Area("Volunteer")]
[Authorize(Roles = AppRoles.Volunteer)]
public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
