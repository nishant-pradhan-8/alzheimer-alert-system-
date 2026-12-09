using alzheimer_alert_system.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Public.Controllers;

[Area("Public")]
[AllowAnonymous]
public class HomeController : Controller
{
    private readonly IPublicService _public;

    public HomeController(IPublicService publicService)
    {
        _public = publicService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? province, string? district, string? municipality)
    {
        var model = await _public.GetAlertsAsync(search, province, district, municipality);
        return View(model);
    }
}
