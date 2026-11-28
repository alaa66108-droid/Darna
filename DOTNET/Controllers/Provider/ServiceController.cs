using Darana.Support;
using Darana.Models;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.Support.Services;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Darana.Controllers.Provider;

[Route("provider"), Authenticate("provider"), EnsureActive, EnsureApproved]
public class ServiceController : Controller
{
    private ServiceProvider ProviderUser() => GuardUser<ServiceProvider>("provider");

    [HttpGet("services", Name = "provider.services")]
    public IActionResult Index()
    {
        var p = ProviderUser();
        var current = Db.ServiceRequests
            .Include(r => r.Project!).ThenInclude(x => x.Owner)
            .Include(r => r.Project!).ThenInclude(x => x.Address)
            .Include(r => r.Offering!).ThenInclude(o => o.Service)
            .Include(r => r.Offering!).ThenInclude(o => o.Area)
            .Where(r => r.Offering!.ServiceProviderID == p.ServiceProviderID && (r.ServiceStatus == "Accepted" || r.ServiceStatus == "In Progress"))
            .ToList().OrderBy(r => r.StartDate).ToList();

        return BladeView("provider.services", new Dictionary<string, object?> { ["current"] = current, ["open"] = TempData.Peek("open_dialog") });
    }

    [HttpGet("offerings", Name = "provider.offerings")]
    public IActionResult Offerings()
    {
        var p = ProviderUser();
        var offerings = Db.ServiceOfferings.Include(o => o.Service).Include(o => o.Area)
            .Where(o => o.ServiceProviderID == p.ServiceProviderID && o.IsActive).OrderBy(o => o.ServiceID).ThenBy(o => o.ServiceAreaID)
            .Select(o => new
            {
                o,
                live = o.Requests.Count(r => ServiceRequest.LIVE.Contains(r.ServiceStatus)),
                used = o.Requests.Count,
                appt = o.Appointments.Count,
            }).ToList()
            .Select(x => { x.o.LiveCount = x.live; x.o.UsedCount = x.used; x.o.ApptCount = x.appt; return x.o; }).ToList();

        var serviceOpts = Service.Ordered(Db).Select(s => new Dictionary<string, object?> { ["value"] = s.ServiceID, ["label"] = Lang.T(s.ServiceName), ["icon"] = s.IconClass }).ToList();
        var areaOpts = Db.ServiceAreas.Where(a => a.IsActive).OrderBy(a => a.ServiceAreaID).ToList()
            .Select(a => new Dictionary<string, object?> { ["value"] = a.ServiceAreaID, ["label"] = Lang.T(a.City), ["sub"] = Lang.T(a.Region) }).ToList();

        return BladeView("provider.offerings", new Dictionary<string, object?>
        {
            ["offerings"] = offerings, ["serviceOpts"] = serviceOpts, ["areaOpts"] = areaOpts, ["open"] = TempData.Peek("open_dialog"),
        });
    }

    private bool ValidOffering(OfferingStoreViewModel request)
    {
        ModelState.Clear();
        TryValidateModel(request);
        if (request.ServiceID != null && !Db.Services.Any(s => s.ServiceID == request.ServiceID && s.IsActive)) ModelState.AddModelError("serviceID", Lang.T("اختر الخدمة."));
        if (request.ServiceAreaID != null && !Db.ServiceAreas.Any(a => a.ServiceAreaID == request.ServiceAreaID && a.IsActive)) ModelState.AddModelError("serviceAreaID", Lang.T("اختر المدينة."));
        return ModelState.IsValid;
    }

    [HttpPost("offerings", Name = "provider.offerings.store")]
    public IActionResult OfferingStore([FromForm] OfferingStoreViewModel request)
    {
        var p = ProviderUser();
        if (!ValidOffering(request)) return FailedValidation();

        var same = Db.ServiceOfferings.FirstOrDefault(o => o.ServiceProviderID == p.ServiceProviderID && o.ServiceID == request.ServiceID && o.ServiceAreaID == request.ServiceAreaID);
        if (same != null && same.IsActive)
        {
            throw ValidationException.WithMessages(new Dictionary<string, string> { ["serviceAreaID"] = Lang.T("تقدّم هذه الخدمة في هذه المدينة مسبقًا.") });
        }

        ServiceOffering o;
        if (same != null)
        {
            same.IsActive = true;
            o = same;
        }
        else
        {
            o = new ServiceOffering { ServiceID = request.ServiceID!.Value, ServiceAreaID = request.ServiceAreaID!.Value, ServiceProviderID = p.ServiceProviderID, IsActive = true };
            Db.ServiceOfferings.Add(o);
        }
        Db.SaveChanges();
        Db.Entry(o).Reference(x => x.Service).Load();
        Db.Entry(o).Reference(x => x.Area).Load();

        return RedirectRoute("provider.offerings").WithToast(Lang.T("تمت إضافة الخدمة"), System.Net.WebUtility.HtmlEncode(Lang.T(o.Service!.ServiceName)) + " · " + System.Net.WebUtility.HtmlEncode(Lang.T(o.Area!.City)));
    }

    [HttpPut("offerings/{offering:int}", Name = "provider.offerings.update")]
    public IActionResult OfferingUpdate([FromForm] OfferingStoreViewModel request, int offering)
    {
        var o = FindOrFail(Db.ServiceOfferings.Find(offering));
        AbortUnless(o.ServiceProviderID == ProviderUser().ServiceProviderID && o.IsActive, 404);
        if (Db.ServiceRequests.Any(r => r.ServiceOfferingID == o.ServiceOfferingID) || Db.Appointments.Any(a => a.ServiceOfferingID == o.ServiceOfferingID))
        {
            return Back().WithToast(Lang.T("تعذّر تعديل الخدمة"), Lang.T("عليها طلبات أو مواعيد. احذفها وأضف خدمة جديدة بدلًا منها."), true);
        }
        if (!ValidOffering(request)) return FailedValidation();
        if (request.ServiceID == o.ServiceID && request.ServiceAreaID == o.ServiceAreaID)
        {
            return RedirectRoute("provider.offerings");
        }

        var same = Db.ServiceOfferings.FirstOrDefault(x => x.ServiceProviderID == o.ServiceProviderID && x.ServiceID == request.ServiceID && x.ServiceAreaID == request.ServiceAreaID);
        if (same != null && same.IsActive)
        {
            return Back().WithInput(Request.Form).WithErrors(new Dictionary<string, string> { ["serviceAreaID"] = Lang.T("تقدّم هذه الخدمة في هذه المدينة مسبقًا.") }).With("open_dialog", "edit-" + o.ServiceOfferingID);
        }

        using (var tx = Db.Database.BeginTransaction())
        {
            if (same != null)
            {
                same.IsActive = true;
                Db.ServiceOfferings.Remove(o);
            }
            else
            {
                o.ServiceID = request.ServiceID!.Value;
                o.ServiceAreaID = request.ServiceAreaID!.Value;
            }
            Db.SaveChanges();
            tx.Commit();
        }

        return RedirectRoute("provider.offerings").WithToast(Lang.T("تم تعديل الخدمة"));
    }

    [HttpDelete("offerings/{offering:int}", Name = "provider.offerings.destroy")]
    public IActionResult OfferingDestroy(int offering)
    {
        var o = FindOrFail(Db.ServiceOfferings.Find(offering));
        AbortUnless(o.ServiceProviderID == ProviderUser().ServiceProviderID, 404);

        Db.Entry(o).Reference(x => x.Service).Load();
        Db.Entry(o).Reference(x => x.Area).Load();
        o.IsActive = false;
        Db.SaveChanges();

        return RedirectRoute("provider.offerings").WithToast(Lang.T("تمت إزالة الخدمة من عروضك"), System.Net.WebUtility.HtmlEncode(Lang.T(o.Service!.ServiceName)) + " · " + System.Net.WebUtility.HtmlEncode(Lang.T(o.Area!.City)) + Lang.T(" · تبقى الطلبات والمواعيد المرتبطة بها متاحة للمتابعة"));
    }

    [HttpPost("services/{serviceRequest:int}/progress", Name = "provider.services.progress")]
    public IActionResult Progress([FromForm] ProgressViewModel request, int serviceRequest)
    {
        var r = FindOrFail(Db.ServiceRequests.Include(x => x.Project).Include(x => x.Offering!).ThenInclude(o => o.Service).FirstOrDefault(x => x.ServiceRequestID == serviceRequest));

        ModelState.Clear();
        if (!TryValidateModel(request)) return FailedValidation();

        try
        {
            RequestService.Progress(Db, Url, ProviderUser(), r, request.ServiceStatus!, request.ServiceProgress!.Value);
        }
        catch (ValidationException e)
        {
            return Back().WithErrors(e.Errors).WithInput(Request.Form).With("open_dialog", "progress-" + r.ServiceRequestID);
        }

        var done = request.ServiceStatus == "Completed";
        return RedirectTo(Url.RouteUrl("provider.services") + "#current").WithToast(
            done ? Lang.T("اكتملت الخدمة ") + r.Ref : Lang.T("تم تحديث نسبة الإنجاز"),
            System.Net.WebUtility.HtmlEncode(Lang.T(r.Offering!.Service!.ServiceName)) + " · <bdi>" + request.ServiceProgress + Lang.T("%</bdi> · أُبلغ المالك"));
    }
}
