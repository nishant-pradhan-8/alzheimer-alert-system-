using Microsoft.AspNetCore.Mvc.Rendering;

namespace alzheimer_alert_system.Helpers;

public static class Nav
{
    public static bool IsActive(ViewContext viewContext, string area, params string[] controllers)
    {
        var currentArea = viewContext.RouteData.Values["area"]?.ToString() ?? string.Empty;
        var currentController = viewContext.RouteData.Values["controller"]?.ToString() ?? string.Empty;

        if (!currentArea.Equals(area, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return controllers.Any(c => currentController.Equals(c, StringComparison.OrdinalIgnoreCase));
    }

    public static string LinkClass(ViewContext viewContext, string area, params string[] controllers)
        => IsActive(viewContext, area, controllers) ? "nav-link active" : "nav-link";
}
