using Darana.Models;
using Darana.Support;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.Support.Services;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Darana.Controllers.Owner;

[Route("owner"), Authenticate("owner"), EnsureActive]
public class AppointmentController : Controller
{
    public static readonly Dictionary<string, string> TABS = new() { ["upcoming"] = "القادمة", ["past"] = "السابقة", ["all"] = "الكل" };

    private HomeOwner OwnerUser() => GuardUser<HomeOwner>("owner");

    [HttpGet("appointments", Name = "owner.appointments")]
    public IActionResult Index()
    {
        var ownerID = OwnerUser().HomeOwnerID;
        var all = Db.Appointments
            .Include(a => a.Project!).ThenInclude(p => p.Address)
            .Include(a => a.Offering!).ThenInclude(o => o.Service)
            .Include(a => a.Offering!).ThenInclude(o => o.Provider)
            .Include(a => a.Offering!).ThenInclude(o => o.Area)
            .Where(a => a.Project!.HomeOwnerID == ownerID && a.Project.ProjectStatus != "Deleted")
            .ToList().OrderByDescending(a => a.AppointmentDate.ToString("yyyyMMdd") + a.TimeString).ToList();
        var today = DateTime.Today;

        var groups = new Dictionary<string, List<Appointment>>
        {
            ["upcoming"] = all.Where(a => a.IsUpcoming()).OrderBy(a => a.AppointmentDate.ToString("yyyyMMdd") + a.TimeString).ToList(),
            ["past"] = all.Where(a => !a.IsUpcoming()).ToList(),
            ["all"] = all,
        };

        var tabIn = Input("tab");
        var tab = tabIn != null && TABS.ContainsKey(tabIn) ? tabIn : "upcoming";
        var selId = QueryInt("appointment");
        var sel = selId != 0 ? all.FirstOrDefault(a => a.AppointmentID == selId) : null;

        return BladeView("owner.appointments", new Dictionary<string, object?> { ["groups"] = groups, ["tab"] = tab, ["list"] = groups[tab], ["sel"] = sel });
    }

    [HttpGet("appointments/create", Name = "owner.appointments.create")]
    public IActionResult Create()
    {
        ServiceProvider provider;
        int? pick = null;
        var offeringID = QueryInt("offering");
        if (offeringID != 0)
        {
            var o = FindOrFail(Db.ServiceOfferings.Find(offeringID));
            provider = FindOrFail(Db.ServiceProviders.Find(o.ServiceProviderID));
            pick = o.ServiceOfferingID;
        }
        else
        {
            provider = FindOrFail(Db.ServiceProviders.Find(QueryInt("provider")));
        }
        AbortUnless(ProviderSearch.IsVisible(Db, provider.ServiceProviderID), 404);
        ProviderSearch.LoadBookableOfferings(Db, provider);
        AbortIf(provider.Offerings.Count == 0, 404);

        var ownerID = OwnerUser().HomeOwnerID;
        var projects = Db.Projects.Include(p => p.Address).Where(p => p.HomeOwnerID == ownerID && p.ProjectStatus == "Active").ToList();
        var cities = projects.Select(p => p.Address!.City).Distinct().ToList();
        var offerings = provider.Offerings.Where(o => cities.Contains(o.Area!.City)).OrderBy(o => o.ServiceID).ThenBy(o => o.ServiceAreaID).ToList();
        var card = ProviderSearch.Card(provider, ProviderSearch.Rating(Db, provider.ServiceProviderID));

        return BladeView("owner.appointment-create", new Dictionary<string, object?>
        {
            ["pv"] = provider, ["offerings"] = offerings, ["projects"] = projects, ["card"] = card,
            ["pick"] = pick != null && offerings.Any(o => o.ServiceOfferingID == pick) ? pick : offerings.FirstOrDefault()?.ServiceOfferingID,
            ["calendar"] = AvailabilityService.Calendar(Db, provider.ServiceProviderID),
        });
    }

    [HttpPost("appointments", Name = "owner.appointments.store")]
    public IActionResult Store([FromForm] AppointmentStoreViewModel request)
    {
        ModelState.Clear();
        if (!TryValidateModel(request)) return FailedValidation();

        var o = Db.ServiceOfferings.Include(x => x.Service).Include(x => x.Area).Include(x => x.Provider).FirstOrDefault(x => x.ServiceOfferingID == request.ServiceOfferingID);
        var p = Db.Projects.Include(x => x.Address).Include(x => x.Owner).FirstOrDefault(x => x.ProjectID == request.ProjectID);
        var a = AppointmentService.Create(Db, Url, OwnerUser().HomeOwnerID, o!, p!, request.AppointmentDate!, request.AppointmentTime!, request.Description);

        return RedirectRoute("owner.appointments", new { tab = "upcoming", appointment = a.AppointmentID })
            .WithToast(Lang.T("تم حجز موعد المعاينة"), System.Net.WebUtility.HtmlEncode(o!.Provider!.FullName) + " · " + DaDate.Full(a.AppointmentDate) + " · <bdi>" + DaDate.Time(a.AppointmentTime) + "</bdi>");
    }

    [HttpPost("appointments/{appointment:int}/cancel", Name = "owner.appointments.cancel")]
    public IActionResult Cancel(int appointment)
    {
        var a = FindOrFail(Db.Appointments.Find(appointment));
        var err = AppointmentService.Cancel(Db, OwnerUser().HomeOwnerID, a);
        if (err != null)
        {
            return Back().WithToast(Lang.T("تعذّر إلغاء الموعد"), err, true);
        }

        return Back().WithToast(Lang.T("تم إلغاء موعد المعاينة"), DaDate.Full(a.AppointmentDate));
    }
}
