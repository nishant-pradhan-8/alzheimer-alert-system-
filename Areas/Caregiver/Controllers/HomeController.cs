using System.Security.Claims;
using alzheimer_alert_system.Models;
using alzheimer_alert_system.Services;
using alzheimer_alert_system.ViewModels.Caregiver;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Caregiver.Controllers;

[Area("Caregiver")]
[Authorize(Roles = AppRoles.Caregiver)]
public class HomeController : Controller
{
    private readonly IPatientService _patients;
    private readonly ICaseService _cases;

    public HomeController(IPatientService patients, ICaseService cases)
    {
        _patients = patients;
        _cases = cases;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("Signed-in user id is missing.");

        var patients = await _patients.ListForCaregiverAsync(userId);
        var openCases = await _cases.ListOpenForCaregiverAsync(userId);

        return View(new CaregiverDashboardViewModel
        {
            Patients = patients,
            OpenCases = openCases
        });
    }
}
