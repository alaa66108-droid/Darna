using Darana.Models;
using Darana.Support;
using Darana.Support.Http;
using Darana.Support.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Darana.Controllers;

public class ProviderDirectoryController : Controller
{
    private readonly IConfiguration _config;

    public ProviderDirectoryController(IConfiguration config) => _config = config;

    [HttpGet("/providers", Name = "providers.index")]
    public IActionResult Index()
    {
        var f = new Dictionary<string, string>();
        foreach (var k in new[] { "service", "city", "phase", "years", "rating", "sort" })
        {
            var v = Input(k);
            if (v != null && v != "") f[k] = v;
        }

        var results = ProviderSearch.Search(Db, f, Math.Max(1, int.TryParse(Input("page"), out var pg) ? pg : 1), _config.GetValue<int>("Darana:PerPage"), Request);

        var serviceOptions = new Dictionary<string, List<Dictionary<string, object?>>>
        {
            [""] = Service.Ordered(Db).Select(s => new Dictionary<string, object?> { ["value"] = s.ServiceID, ["label"] = Lang.T(s.ServiceName), ["icon"] = s.IconClass, ["count"] = "" }).ToList(),
        };

        var moreCount = new[] { "years", "rating" }.Count(f.ContainsKey) + ((f.TryGetValue("sort", out var so) ? so : "rating") != "rating" ? 1 : 0);

        return BladeView("providers.index", new Dictionary<string, object?>
        {
            ["results"] = results,
            ["f"] = f,
            ["serviceOptions"] = serviceOptions,
            ["cities"] = Db.ServiceAreas.Where(a => a.IsActive).OrderBy(a => a.ServiceAreaID).Select(a => a.City).ToList().Distinct().ToList(),
            ["moreCount"] = moreCount,
        });
    }

    [HttpGet("/providers/{provider:int}", Name = "providers.show")]
    public IActionResult Show(int provider)
    {
        var p = FindOrFail(Db.ServiceProviders.Find(provider));
        var guard = Actor.Guard(HttpContext);
        var visible = ProviderSearch.IsVisible(Db, p.ServiceProviderID);
        if (!visible && guard != "admin" && !OwnerWorksWith(p))
        {
            throw new HttpStatusException(404);
        }

        ProviderSearch.LoadBookableOfferings(Db, p);
        Db.Entry(p).Collection(x => x.Portfolio).Load();

        var rating = ProviderSearch.Rating(Db, p.ServiceProviderID);
        var card = ProviderSearch.Card(p, rating);

        var projects = new List<Project>();
        if (guard == "owner")
        {
            var ownerID = Actor.Id(HttpContext, "owner");
            projects = Db.Projects.Include(x => x.Address).Where(x => x.HomeOwnerID == ownerID && x.ProjectStatus == "Active").ToList();
        }

        var reviews = Db.Ratings.Include(r => r.Request!).ThenInclude(r => r.Offering!).ThenInclude(o => o.Service)
            .Include(r => r.Request!).ThenInclude(r => r.Project!).ThenInclude(x => x.Owner)
            .Where(r => r.Request!.Offering!.ServiceProviderID == p.ServiceProviderID)
            .OrderByDescending(r => r.RatingDate).Take(6).ToList();

        return BladeView("providers.show", new Dictionary<string, object?>
        {
            ["provider"] = p, ["rating"] = rating, ["card"] = card, ["projects"] = projects, ["visible"] = visible, ["reviews"] = reviews,
        });
    }

    private bool OwnerWorksWith(ServiceProvider p)
    {
        if (Actor.Guard(HttpContext) != "owner")
        {
            return false;
        }

        var ownerID = Actor.Id(HttpContext, "owner");
        return Db.ServiceRequests.Any(r => r.Offering!.ServiceProviderID == p.ServiceProviderID && r.Project!.HomeOwnerID == ownerID);
    }
}
