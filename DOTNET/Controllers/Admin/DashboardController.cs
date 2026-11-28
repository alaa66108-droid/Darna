using Darana.Support;
using Darana.Models;
using Darana.Support.Middleware;
using Darana.Support.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Darana.Controllers.Admin;

[Route("admin"), Authenticate("admin"), EnsureActive]
public class DashboardController : Controller
{
    public const int LIST = 30;

    public static List<Subscription> RecentlyExpired(Darana.Data.AppDbContext db)
    {
        var today = DateTime.Today;
        return db.Subscriptions.Include(s => s.Plan).Include(s => s.Provider).Include(s => s.Payment)
            .Where(s => s.SubscriptionStatus == "Active" || s.SubscriptionStatus == "Expired" || s.SubscriptionStatus == "Pending").ToList()
            .Where(s => s.SubscriptionStatus != "Pending" || s.Payment?.PaymentStatus == "Paid")
            .GroupBy(s => s.ServiceProviderID)
            .Select(g => g.OrderByDescending(s => s.EndDate).First())
            .Where(s => s.EndDate.Date <= today && s.EndDate.Date >= today.AddDays(-7))
            .OrderByDescending(s => s.EndDate).ToList();
    }

    [HttpGet("", Name = "admin.dashboard")]
    public IActionResult Index()
    {
        Dictionary<string, int> Count<T>(IQueryable<T> set, System.Linq.Expressions.Expression<Func<T, string>> col) =>
            set.GroupBy(col).Select(g => new { k = g.Key, n = g.Count() }).ToDictionary(x => x.k, x => x.n);

        var year = DateTime.Now.Year;
        return BladeView("admin.dashboard", new Dictionary<string, object?>
        {
            ["owners"] = Count(Db.HomeOwners, x => x.AccountStatus),
            ["providers"] = Count(Db.ServiceProviders, x => x.ApprovalStatus),
            ["projects"] = Count(Db.Projects, x => x.ProjectStatus),
            ["requests"] = Count(Db.ServiceRequests, x => x.ServiceStatus),
            ["appointments"] = Count(Db.Appointments, x => x.AppointmentStatus),
            ["services"] = Db.Services.Count(),
            ["areas"] = Db.ServiceAreas.Count(),
            ["visible"] = ProviderSearch.Visible(Db).Count(),
            ["pending"] = Db.ServiceProviders.Where(p => p.ApprovalStatus == "Pending").OrderBy(p => p.RegistrationDate).ToList()
                .Select(p => { p.PortfolioCount = Db.PortfolioFiles.Count(f => f.ServiceProviderID == p.ServiceProviderID); return p; }).ToList(),
            ["payments"] = Db.Payments.Include(p => p.Subscription!).ThenInclude(s => s.Plan).Include(p => p.Subscription!).ThenInclude(s => s.Provider)
                .OrderByDescending(p => p.PaymentDate).Take(6).ToList(),
            ["revenue"] = (double)(Db.Payments.Where(p => p.PaymentStatus == "Paid" && p.PaymentDate.Year == year).Sum(p => (decimal?)p.Amount) ?? 0m),
            ["subscribed"] = Db.Subscriptions.Where(s => s.SubscriptionStatus == "Active").Select(s => s.ServiceProviderID).Distinct().Count(),
            ["providerList"] = Db.ServiceProviders.OrderByDescending(p => p.RegistrationDate).Take(LIST).ToList(),
            ["projectList"] = Db.Projects.Include(p => p.Owner).OrderByDescending(p => p.ProjectID).Take(LIST).ToList(),
            ["requestList"] = Db.ServiceRequests.Include(r => r.Project!).ThenInclude(p => p.Owner).Include(r => r.Offering!).ThenInclude(o => o.Provider)
                .OrderByDescending(r => r.RequestDate).Take(LIST).ToList(),
            ["appointmentList"] = Db.Appointments.Include(a => a.Project!).ThenInclude(p => p.Owner).Include(a => a.Offering!).ThenInclude(o => o.Provider)
                .OrderByDescending(a => a.AppointmentDate).ThenByDescending(a => a.AppointmentTime).Take(LIST).ToList(),
            ["expired"] = RecentlyExpired(Db),
            ["chart"] = AdminChart(),
        });
    }

    private Dictionary<string, object?> AdminChart()
    {
        var since = Chart.Since();
        var paid = Db.Payments.Where(p => p.PaymentStatus == "Paid" && p.PaymentDate >= since).Select(p => new { p.PaymentDate, p.Amount }).ToList();
        var reqs = Db.ServiceRequests.Where(r => r.RequestDate >= since).Select(r => r.RequestDate).ToList();
        return new Dictionary<string, object?>
        {
            ["type"] = "area",
            ["money"] = true,
            ["labels"] = Chart.Labels(),
            ["series"] = new List<Dictionary<string, object?>>
            {
                new() { ["label"] = Lang.T("إيرادات الاشتراكات (ر.س)"), ["data"] = Chart.Series(paid, p => p.PaymentDate, 6, p => (double)p.Amount), ["color"] = "brown", ["axis"] = "y" },
                new() { ["label"] = Lang.T("طلبات الخدمة الجديدة"), ["data"] = Chart.Series(reqs, d => d), ["color"] = "green", ["axis"] = "y2" },
            },
        };
    }
}
