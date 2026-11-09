using alzheimer_alert_system.Services;
using alzheimer_alert_system.ViewModels.Public;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Public.Controllers;

[Area("Public")]
[AllowAnonymous]
public class CasesController : Controller
{
    private readonly IPublicService _public;

    public CasesController(IPublicService publicService)
    {
        _public = publicService;
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var details = await _public.GetCaseDetailsAsync(id);
        if (details is null)
        {
            return NotFound();
        }

        return View(details);
    }

    [HttpGet]
    public async Task<IActionResult> SubmitSighting(int id)
    {
        var form = await _public.GetSubmitSightingFormAsync(id);
        if (form is null)
        {
            TempData["ErrorMessage"] = "This alert is no longer active.";
            return RedirectToAction("Index", "Home");
        }

        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitSighting(PublicSubmitSightingViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await FillPatientNameAsync(model);
            return View(model);
        }

        var result = await _public.SubmitSightingAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            await FillPatientNameAsync(model);
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = model.CaseId });
    }

    private async Task FillPatientNameAsync(PublicSubmitSightingViewModel model)
    {
        var form = await _public.GetSubmitSightingFormAsync(model.CaseId);
        if (form is not null)
        {
            model.PatientName = form.PatientName;
        }
    }
}
