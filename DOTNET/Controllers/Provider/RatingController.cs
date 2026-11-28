using Darana.Models;
using Darana.Support.Middleware;
using Darana.Support.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Darana.Controllers.Provider;

[Route("provider"), Authenticate("provider"), EnsureActive, EnsureApproved]
public class RatingController : Controller
{
    [HttpGet("ratings", Name = "provider.ratings")]
    public IActionResult Index()
    {
        var p = GuardUser<ServiceProvider>("provider");
        var ratings = Db.Ratings
            .Include(r => r.Request!).ThenInclude(r => r.Offering!).ThenInclude(o => o.Service)
            .Include(r => r.Request!).ThenInclude(r => r.Project!).ThenInclude(x => x.Owner)
            .Where(r => r.Request!.Offering!.ServiceProviderID == p.ServiceProviderID)
            .OrderByDescending(r => r.RatingDate).ToList();

        return BladeView("provider.ratings", new Dictionary<string, object?> { ["ratings"] = ratings, ["sum"] = ProviderSearch.Rating(Db, p.ServiceProviderID) });
    }
}
