using alzheimer_alert_system.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Public.Controllers;

[Area("Public")]
[AllowAnonymous]
public class ContactsController : Controller
{
    private readonly IPublicService _public;

    public ContactsController(IPublicService publicService)
    {
        _public = publicService;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View(_public.GetEmergencyContacts());
    }
}
