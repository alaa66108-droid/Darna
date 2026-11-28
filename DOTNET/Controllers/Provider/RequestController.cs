using Darana.Support;
using Darana.Models;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.Support.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Darana.Controllers.Provider;

[Route("provider"), Authenticate("provider"), EnsureActive, EnsureApproved]
public class RequestController : Controller
{
    public static readonly Dictionary<string, string> TABS = new() { ["all"] = "الكل", ["pending"] = "طلبات معلّقة", ["accepted"] = "مقبولة", ["rejected"] = "مرفوضة" };

    public static readonly Dictionary<string, string> SORTS = new() { ["start_asc"] = "الأقرب بدءًا", ["start_desc"] = "الأبعد بدءًا", ["owner"] = "اسم المالك (أ – ي)" };

    private readonly ILogger<RequestController> _log;

    public RequestController(ILogger<RequestController> log) => _log = log;

    private ServiceProvider ProviderUser() => GuardUser<ServiceProvider>("provider");

    [HttpGet("requests", Name = "provider.requests")]
    public IActionResult Index()
    {
        var pid = ProviderUser().ServiceProviderID;
        var all = Db.ServiceRequests
            .Include(r => r.Project!).ThenInclude(p => p.Address)
            .Include(r => r.Project!).ThenInclude(p => p.Owner)
            .Include(r => r.Project!).ThenInclude(p => p.Requests)
            .Include(r => r.Offering!).ThenInclude(o => o.Service)
            .Include(r => r.Offering!).ThenInclude(o => o.Area)
            .Where(r => r.Offering!.ServiceProviderID == pid).ToList();

        var sortIn = Input("sort");
        var sort = sortIn != null && SORTS.ContainsKey(sortIn) ? sortIn : "start_asc";
        all = sort switch
        {
            "start_desc" => all.OrderByDescending(r => r.StartDate.ToString("yyyyMMdd") + r.ServiceRequestID.ToString().PadLeft(8, '0')).ToList(),
            "owner" => all.OrderBy(r => r.Project!.Owner!.FullName).ToList(),
            _ => all.OrderBy(r => r.StartDate.ToString("yyyyMMdd") + r.ServiceRequestID.ToString().PadLeft(8, '0')).ToList(),
        };

        var groups = new Dictionary<string, List<ServiceRequest>>
        {
            ["all"] = all,
            ["pending"] = all.Where(r => r.ServiceStatus == "Pending" && !r.Project!.IsDeleted()).ToList(),
            ["accepted"] = all.Where(r => r.ServiceStatus is "Accepted" or "In Progress" or "Completed").ToList(),
            ["rejected"] = all.Where(r => r.ServiceStatus == "Rejected").ToList(),
        };

        var tabIn = Input("tab");
        var tab = tabIn != null && TABS.ContainsKey(tabIn) ? tabIn : "all";
        var selId = QueryInt("request");
        var sel = selId != 0 ? all.FirstOrDefault(r => r.ServiceRequestID == selId) : null;

        Appointment? lastAppt = null;
        if (sel != null)
        {
            lastAppt = Db.Appointments.Where(a => a.ProjectID == sel.ProjectID && a.Offering!.ServiceProviderID == pid)
                .OrderByDescending(a => a.AppointmentDate).FirstOrDefault();
        }

        var failed = Input("failed");
        return BladeView("provider.requests", new Dictionary<string, object?>
        {
            ["groups"] = groups, ["tab"] = tab, ["sort"] = sort, ["list"] = groups[tab], ["sel"] = sel, ["lastAppt"] = lastAppt,
            ["failed"] = failed is "accept" or "reject" ? failed : null,
        });
    }

    [HttpPost("requests/{serviceRequest:int}/accept", Name = "provider.requests.accept")]
    public IActionResult Accept(int serviceRequest)
    {
        return Decide(Load(serviceRequest), true);
    }

    [HttpPost("requests/{serviceRequest:int}/reject", Name = "provider.requests.reject")]
    public IActionResult Reject(int serviceRequest)
    {
        return Decide(Load(serviceRequest), false);
    }

    private ServiceRequest Load(int id) =>
        FindOrFail(Db.ServiceRequests.Include(r => r.Project!).ThenInclude(p => p.Owner).Include(r => r.Offering).FirstOrDefault(r => r.ServiceRequestID == id));

    private IActionResult Decide(ServiceRequest r, bool accept)
    {
        var back = new Dictionary<string, object?> { ["tab"] = Input("tab") ?? "all", ["sort"] = Input("sort") ?? "start_asc", ["request"] = r.ServiceRequestID };
        string? err;
        try
        {
            err = RequestService.Decide(Db, Url, ProviderUser(), r, accept);
        }
        catch (Exception e)
        {
            _log.LogError("Decision save failed: " + e.Message);
            back["failed"] = accept ? "accept" : "reject";
            return RedirectRoute("provider.requests", back);
        }

        if (err != null)
        {
            return RedirectRoute("provider.requests", back).WithToast(err, null, true);
        }

        var owner = r.Project!.Owner!.FullName;
        return RedirectRoute("provider.requests", back).With("decided", accept ? "accept" : "reject")
            .WithToast((accept ? Lang.T("تم قبول الطلب ") : Lang.T("تم رفض الطلب ")) + r.Ref, Lang.T("أُبلغ ") + System.Net.WebUtility.HtmlEncode(owner) + Lang.T(" بقرارك"), !accept);
    }
}
