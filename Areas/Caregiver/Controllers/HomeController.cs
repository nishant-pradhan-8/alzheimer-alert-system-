using alzheimer_alert_system.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Caregiver.Controllers;

[Area("Caregiver")]
[Authorize(Roles = AppRoles.Caregiver)]
public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
