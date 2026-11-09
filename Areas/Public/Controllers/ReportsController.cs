using alzheimer_alert_system.Services;
using alzheimer_alert_system.ViewModels.Public;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Public.Controllers;

[Area("Public")]
[AllowAnonymous]
public class ReportsController : Controller
{
    private readonly IPublicService _public;

    public ReportsController(IPublicService publicService)
    {
        _public = publicService;
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new PublicFoundReportViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PublicFoundReportViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _public.SubmitFoundReportAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Create));
    }
}
