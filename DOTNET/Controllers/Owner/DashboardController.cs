using Darana.Models;
using Darana.Support.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Darana.Controllers.Owner;

[Route("owner"), Authenticate("owner"), EnsureActive]
public class DashboardController : Controller
{
    [HttpGet("", Name = "owner.dashboard")]
    public IActionResult Index()
    {
        var owner = GuardUser<HomeOwner>("owner");
        var projects = Db.Projects
            .Include(x => x.Address)
            .Include(x => x.Requests).ThenInclude(r => r.Offering!).ThenInclude(o => o.Service)
            .Include(x => x.Requests).ThenInclude(r => r.Offering!).ThenInclude(o => o.Provider)
            .Include(x => x.Requests).ThenInclude(r => r.Rating)
            .Include(x => x.Appointments).ThenInclude(a => a.Offering!).ThenInclude(o => o.Provider)
            .Include(x => x.Appointments).ThenInclude(a => a.Offering!).ThenInclude(o => o.Service)
            .Where(x => x.HomeOwnerID == owner.HomeOwnerID && x.ProjectStatus == "Active").OrderByDescending(x => x.ProjectID).ToList();

        if (projects.Count == 0)
        {
            return RedirectRoute("owner.projects");
        }

        var pid = QueryInt("project");
        var p = projects.FirstOrDefault(x => x.ProjectID == pid) ?? projects.First();

        var today = DateTime.Today;
        var upcoming = Db.Appointments.Include(a => a.Project).Include(a => a.Offering!).ThenInclude(o => o.Provider).Include(a => a.Offering!).ThenInclude(o => o.Service)
            .Where(a => a.Project!.HomeOwnerID == owner.HomeOwnerID && a.Project.ProjectStatus == "Active")
            .Where(a => new[] { "Pending", "Accepted" }.Contains(a.AppointmentStatus) && a.AppointmentDate.Date >= today)
            .OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime).Take(5).ToList();

        var providers = p.Requests.Where(r => new[] { "Accepted", "In Progress", "Completed" }.Contains(r.ServiceStatus))
            .Select(r => r.Offering!.Provider!).DistinctBy(x => x.ServiceProviderID).ToList();

        return BladeView("owner.dashboard", new Dictionary<string, object?>
        {
            ["owner"] = owner, ["projects"] = projects, ["p"] = p, ["upcoming"] = upcoming, ["providers"] = providers,
        });
    }
}
