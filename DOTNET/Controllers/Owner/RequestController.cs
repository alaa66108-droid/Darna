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
public class RequestController : Controller
{
    private HomeOwner OwnerUser() => GuardUser<HomeOwner>("owner");

    public static readonly Dictionary<string, string> TABS = new() { ["all"] = "الكل", ["pending"] = "بانتظار الرد", ["active"] = "جارية", ["completed"] = "مكتملة" };

    [HttpGet("requests", Name = "owner.requests")]
    public IActionResult Index()
    {
        var ownerID = OwnerUser().HomeOwnerID;
        var all = Db.ServiceRequests
            .Include(r => r.Project!).ThenInclude(p => p.Address)
            .Include(r => r.Project!).ThenInclude(p => p.Owner)
            .Include(r => r.Offering!).ThenInclude(o => o.Service)
            .Include(r => r.Offering!).ThenInclude(o => o.Provider)
            .Include(r => r.Offering!).ThenInclude(o => o.Area)
            .Include(r => r.Rating)
            .Where(r => r.Project!.HomeOwnerID == ownerID && r.Project.ProjectStatus != "Deleted")
            .ToList().OrderByDescending(r => r.RequestDate).ToList();

        var groups = new Dictionary<string, List<ServiceRequest>>
        {
            ["all"] = all,
            ["pending"] = all.Where(r => r.ServiceStatus == "Pending").ToList(),
            ["active"] = all.Where(r => r.ServiceStatus is "Accepted" or "In Progress").ToList(),
            ["completed"] = all.Where(r => r.ServiceStatus == "Completed").ToList(),
        };

        var tabIn = Input("tab");
        var tab = tabIn != null && TABS.ContainsKey(tabIn) ? tabIn : "all";
        var selId = QueryInt("request");
        var sel = selId != 0 ? all.FirstOrDefault(r => r.ServiceRequestID == selId) : null;

        Appointment? lastAppt = null;
        if (sel != null)
        {
            lastAppt = Db.Appointments.Where(a => a.ProjectID == sel.ProjectID && a.Offering!.ServiceProviderID == sel.Offering!.ServiceProviderID)
                .OrderByDescending(a => a.AppointmentDate).FirstOrDefault();
        }

        return BladeView("owner.requests", new Dictionary<string, object?> { ["groups"] = groups, ["tab"] = tab, ["list"] = groups[tab], ["sel"] = sel, ["lastAppt"] = lastAppt });
    }

    [HttpGet("requests/create", Name = "owner.requests.create")]
    public IActionResult Create()
    {
        var id = QueryInt("offering");
        var o = FindOrFail(Db.ServiceOfferings.Include(x => x.Service).Include(x => x.Area)
            .Include(x => x.Provider!).ThenInclude(p => p.Offerings).ThenInclude(x => x.Service)
            .Include(x => x.Provider!).ThenInclude(p => p.Offerings).ThenInclude(x => x.Area)
            .FirstOrDefault(x => x.ServiceOfferingID == id));
        AbortUnless(ProviderSearch.OfferingIsVisible(Db, o), 404);
        ProviderSearch.LoadBookableOfferings(Db, o.Provider!);

        var ownerID = OwnerUser().HomeOwnerID;
        var projects = Db.Projects.Include(p => p.Address).Where(p => p.HomeOwnerID == ownerID && p.ProjectStatus == "Active")
            .ToList().Where(p => p.Address!.City == o.Area!.City).ToList();
        var card = ProviderSearch.Card(o.Provider!, ProviderSearch.Rating(Db, o.ServiceProviderID));

        return BladeView("owner.request-create", new Dictionary<string, object?> { ["o"] = o, ["projects"] = projects, ["card"] = card });
    }

    [HttpPost("requests", Name = "owner.requests.store")]
    public IActionResult Store([FromForm] RequestStoreViewModel request)
    {
        ModelState.Clear();
        if (!TryValidateModel(request)) return FailedValidation();

        var o = Db.ServiceOfferings.Include(x => x.Service).Include(x => x.Area).Include(x => x.Provider).FirstOrDefault(x => x.ServiceOfferingID == request.ServiceOfferingID);
        var p = Db.Projects.Include(x => x.Address).Include(x => x.Owner).FirstOrDefault(x => x.ProjectID == request.ProjectID);
        var r = RequestService.Create(Db, Url, OwnerUser().HomeOwnerID, o!, p!, request.StartDate!);

        return RedirectRoute("owner.requests", new { request = r.ServiceRequestID })
            .WithToast(Lang.T("تم إرسال طلب ") + Lang.T(o!.Service!.ServiceName), Lang.T("إلى ") + System.Net.WebUtility.HtmlEncode(o.Provider!.FullName) + " · <bdi>" + System.Net.WebUtility.HtmlEncode(r.Ref) + "</bdi>");
    }

    [HttpPost("requests/{serviceRequest:int}/cancel", Name = "owner.requests.cancel")]
    public IActionResult Cancel(int serviceRequest)
    {
        var r = FindOrFail(Db.ServiceRequests.Include(x => x.Project).Include(x => x.Offering!).ThenInclude(o => o.Service).FirstOrDefault(x => x.ServiceRequestID == serviceRequest));
        var was = r.ServiceStatus;
        try
        {
            RequestService.Cancel(Db, OwnerUser().HomeOwnerID, r);
        }
        catch (ValidationException e)
        {
            return Back().WithToast(Lang.T("تعذّر إلغاء الطلب"), System.Net.WebUtility.HtmlEncode(e.Errors.Values.FirstOrDefault()), true);
        }

        return Back().WithToast(was == "Pending" ? Lang.T("تم سحب الطلب ") + r.Ref : Lang.T("تمت إزالة المزوّد من المشروع"),
            System.Net.WebUtility.HtmlEncode(Lang.T(r.Offering!.Service!.ServiceName)) + " · " + System.Net.WebUtility.HtmlEncode(r.Project!.ProjectName));
    }

    [HttpPost("requests/{serviceRequest:int}/start-date", Name = "owner.requests.start")]
    public IActionResult StartDate(int serviceRequest)
    {
        var r = FindOrFail(Db.ServiceRequests.Include(x => x.Project).Include(x => x.Offering!).ThenInclude(o => o.Service).FirstOrDefault(x => x.ServiceRequestID == serviceRequest));
        var startDate = Input("startDate") ?? "";
        if (!System.Text.RegularExpressions.Regex.IsMatch(startDate, @"^\d{4}-\d{2}-\d{2}$"))
        {
            return Back().WithErrors(new Dictionary<string, string> { ["startDate"] = Lang.T("اختر تاريخ بدء الخدمة.") }).With("open_dialog", "date-" + r.ServiceRequestID);
        }

        try
        {
            RequestService.SetStartDate(Db, OwnerUser().HomeOwnerID, r, startDate);
        }
        catch (ValidationException e)
        {
            return Back().WithErrors(e.Errors).WithInput(Request.Form).With("open_dialog", "date-" + r.ServiceRequestID);
        }

        return Back().WithToast(Lang.T("تم تغيير تاريخ البدء"), System.Net.WebUtility.HtmlEncode(Lang.T(r.Offering!.Service!.ServiceName)) + " · " + DaDate.Human(startDate));
    }
}
