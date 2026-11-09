using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Public.Controllers;

[Area("Public")]
[AllowAnonymous]
public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
