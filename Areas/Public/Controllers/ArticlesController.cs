using alzheimer_alert_system.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace alzheimer_alert_system.Areas.Public.Controllers;

[Area("Public")]
[AllowAnonymous]
public class ArticlesController : Controller
{
    private readonly IPublicService _public;

    public ArticlesController(IPublicService publicService)
    {
        _public = publicService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var articles = await _public.ListPublishedArticlesAsync();
        return View(articles);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var article = await _public.GetPublishedArticleAsync(id);
        if (article is null)
        {
            return NotFound();
        }

        return View(article);
    }
}
