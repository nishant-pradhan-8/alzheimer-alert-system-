using System.Diagnostics;
using alzheimer_alert_system.Models;
using alzheimer_alert_system.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Controllers;

public class HomeController : Controller
{
    private readonly IPublicService _public;

    public HomeController(IPublicService publicService)
    {
        _public = publicService;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index()
    {
        var model = await _public.GetLandingAsync();
        return View(model);
    }

    [AllowAnonymous]
    public IActionResult Privacy()
    {
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Status(int code)
    {
        Response.StatusCode = code;
        ViewData["StatusCode"] = code;
        ViewData["Title"] = code == 404 ? "Page not found" : "Something went wrong";
        return View();
    }
}
