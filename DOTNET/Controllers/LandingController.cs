using Darana.Support;
using Darana.Models;
using Darana.Support.Services;
using Microsoft.AspNetCore.Mvc;

namespace Darana.Controllers;

public class LandingController : Controller
{
    [HttpGet("/", Name = "home")]
    public IActionResult Choose()
    {
        return BladeView("choose");
    }

    [HttpGet("/owners", Name = "landing.owner")]
    public IActionResult Owner()
    {
        var visible = ProviderSearch.WithBookableOfferings(ProviderSearch.Visible(Db)).ToList().Where(p => p.Offerings.Count > 0).ToList();
        var ids = visible.Select(p => p.ServiceProviderID).ToList();
        var services = Service.Ordered(Db);
        var cities = visible.SelectMany(p => p.Offerings.Select(o => o.Area!.City)).Distinct().ToList();

        var groups = new Dictionary<string, Dictionary<string, object?>>();
        foreach (var (key, (label, desc, image)) in Service.GROUPS)
        {
            groups[key] = new() { ["label"] = Lang.T(label), ["desc"] = Lang.T(desc), ["image"] = image, ["services"] = services.Where(s => s.Group == key).ToList() };
        }

        return BladeView("landing", new Dictionary<string, object?>
        {
            ["stats"] = new Dictionary<string, object>
            {
                ["providers"] = ids.Count,
                ["services"] = services.Count,
                ["areas"] = cities.Count,
                ["rating"] = ProviderSearch.AverageRating(Db, ids),
            },
            ["groups"] = groups,
            ["maintenance"] = services.Where(s => Service.MAINTENANCE.Contains(s.ServiceID)).ToList(),
            ["top"] = ProviderSearch.Top(Db, 3),
        });
    }

    [HttpGet("/for-providers", Name = "landing.provider")]
    public IActionResult Provider()
    {
        return BladeView("landing-provider", new Dictionary<string, object?> { ["plans"] = Plans.Cards(Db) });
    }
}
