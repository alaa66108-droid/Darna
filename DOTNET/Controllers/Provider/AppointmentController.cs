using Darana.Models;
using Darana.Support.Middleware;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Darana.Controllers.Provider;

[Route("provider"), Authenticate("provider"), EnsureActive, EnsureApproved]
public class AppointmentController : Controller
{
    public static readonly Dictionary<string, string> TABS = new() { ["all"] = "الكل", ["accepted"] = "المؤكّدة", ["rejected"] = "الملغاة" };

    private ServiceProvider ProviderUser() => GuardUser<ServiceProvider>("provider");

    [HttpGet("appointments", Name = "provider.appointments")]
    public IActionResult Index()
    {
        var pid = ProviderUser().ServiceProviderID;
        var all = Db.Appointments
            .Include(a => a.Project!).ThenInclude(p => p.Address)
            .Include(a => a.Project!).ThenInclude(p => p.Owner)
            .Include(a => a.Offering!).ThenInclude(o => o.Service)
            .Include(a => a.Offering!).ThenInclude(o => o.Area)
            .Where(a => a.Offering!.ServiceProviderID == pid)
            .ToList().OrderBy(a => a.AppointmentDate.ToString("yyyyMMdd") + a.TimeString).ToList();

        var groups = new Dictionary<string, List<Appointment>>
        {
            ["all"] = all,
            ["accepted"] = all.Where(a => a.ShownStatus is "Pending" or "Accepted" or "Completed").ToList(),
            ["rejected"] = all.Where(a => a.AppointmentStatus is "Rejected" or "Cancelled").ToList(),
        };

        var tabIn = Input("tab");
        var tab = tabIn != null && TABS.ContainsKey(tabIn) ? tabIn : "all";
        var selId = QueryInt("appointment");
        var sel = selId != 0 ? all.FirstOrDefault(a => a.AppointmentID == selId) : null;

        return BladeView("provider.appointments", new Dictionary<string, object?> { ["groups"] = groups, ["tab"] = tab, ["list"] = groups[tab], ["sel"] = sel });
    }
}
