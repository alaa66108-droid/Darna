using Darana.Support;
using Darana.Models;
using Darana.Support.Middleware;
using Darana.Support.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Darana.Controllers.Provider;

[Route("provider"), Authenticate("provider"), EnsureActive, EnsureApproved]
public class DashboardController : Controller
{
    [HttpGet("", Name = "provider.dashboard")]
    public IActionResult Index()
    {
        var p = GuardUser<ServiceProvider>("provider");
        var reqs = Db.ServiceRequests
            .Include(r => r.Project!).ThenInclude(x => x.Owner)
            .Include(r => r.Project!).ThenInclude(x => x.Address)
            .Include(r => r.Offering!).ThenInclude(o => o.Service)
            .Include(r => r.Offering!).ThenInclude(o => o.Area)
            .Where(r => r.Offering!.ServiceProviderID == p.ServiceProviderID).ToList();
        var sub = Db.Subscriptions.Include(s => s.Plan).Include(s => s.Payment)
            .Where(s => s.ServiceProviderID == p.ServiceProviderID && (s.SubscriptionStatus == "Active" || s.SubscriptionStatus == "Pending"))
            .OrderByDescending(s => s.StartDate).ToList();
        var today = DateTime.Today;
        var appts = Db.Appointments.Include(a => a.Project!).ThenInclude(x => x.Owner).Include(a => a.Offering!).ThenInclude(o => o.Service)
            .Where(a => a.Offering!.ServiceProviderID == p.ServiceProviderID)
            .Where(a => (a.AppointmentStatus == "Pending" || a.AppointmentStatus == "Accepted") && a.AppointmentDate.Date >= today)
            .OrderBy(a => a.AppointmentDate).ThenBy(a => a.AppointmentTime).Take(5).ToList();

        return BladeView("provider.dashboard", new Dictionary<string, object?>
        {
            ["p"] = p,
            ["current"] = reqs.Where(r => r.ServiceStatus is "Accepted" or "In Progress").OrderBy(r => r.StartDate).ToList(),
            ["total"] = reqs.Count,
            ["pending"] = reqs.Where(r => r.ServiceStatus == "Pending" && !r.Project!.IsDeleted()).OrderBy(r => r.StartDate).ToList(),
            ["rating"] = ProviderSearch.Rating(Db, p.ServiceProviderID),
            ["active"] = sub.FirstOrDefault(s => s.SubscriptionStatus == "Active"),
            ["queued"] = sub.FirstOrDefault(s => s.SubscriptionStatus == "Pending"),
            ["visible"] = ProviderSearch.IsVisible(Db, p.ServiceProviderID),
            ["appts"] = appts,
            ["completed"] = reqs.Count(r => r.ServiceStatus == "Completed"),
            ["chart"] = new Dictionary<string, object?>
            {
                ["type"] = "area",
                ["labels"] = Chart.Labels(),
                ["series"] = new List<Dictionary<string, object?>>
                {
                    new() { ["label"] = Lang.T("الطلبات الواردة"), ["data"] = Chart.Series(reqs, r => r.RequestDate), ["color"] = "brown", ["axis"] = "y" },
                    new() { ["label"] = Lang.T("الطلبات المقبولة"), ["data"] = Chart.Series(reqs.Where(r => Contact.OPEN.Contains(r.ServiceStatus)), r => r.RequestDate), ["color"] = "green", ["axis"] = "y" },
                },
            },
        });
    }
}
