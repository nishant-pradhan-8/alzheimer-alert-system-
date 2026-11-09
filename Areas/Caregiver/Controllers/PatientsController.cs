using System.Security.Claims;
using alzheimer_alert_system.Models;
using alzheimer_alert_system.Services;
using alzheimer_alert_system.ViewModels.Patients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Caregiver.Controllers;

[Area("Caregiver")]
[Authorize(Roles = AppRoles.Caregiver)]
public class PatientsController : Controller
{
    private readonly IPatientService _patients;

    public PatientsController(IPatientService patients)
    {
        _patients = patients;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var caregiverId = RequireUserId();
        var patients = await _patients.ListForCaregiverAsync(caregiverId);
        return View(new PatientIndexViewModel { Patients = patients });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var details = await _patients.GetDetailsAsync(id, RequireUserId());
        if (details is null)
        {
            TempData["ErrorMessage"] = "Patient not found.";
            return RedirectToAction(nameof(Index));
        }

        return View(details);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new PatientFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PatientFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _patients.CreateAsync(model, RequireUserId());
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            return View(model);
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = result.PatientId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _patients.GetForEditAsync(id, RequireUserId());
        if (model is null)
        {
            TempData["ErrorMessage"] = "Patient not found.";
            return RedirectToAction(nameof(Index));
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(PatientFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _patients.UpdateAsync(model, RequireUserId());
        if (!result.Succeeded)
        {
            TempData["ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = result.PatientId });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var details = await _patients.GetDetailsAsync(id, RequireUserId());
        if (details is null)
        {
            TempData["ErrorMessage"] = "Patient not found.";
            return RedirectToAction(nameof(Index));
        }

        return View(details);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await _patients.DeleteAsync(id, RequireUserId());
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    private string RequireUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            throw new InvalidOperationException("Signed-in user id is missing.");
        }

        return userId;
    }
}
