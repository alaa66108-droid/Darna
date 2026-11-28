using Darana.Support;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.Support.Pagination;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Darana.Controllers.Admin;

[Route("admin"), Authenticate("admin"), EnsureActive]
public class ServiceController : Controller
{
    [HttpGet("services", Name = "admin.services.index")]
    public IActionResult Index()
    {
        var q = Db.Services.AsQueryable();
        var s = (Input("q") ?? "").Trim();
        if (s != "")
        {
            q = q.Where(w => w.ServiceName.Contains(s) || w.Description.Contains(s));
        }

        var status = Input("status");
        if (status is "active" or "stopped")
        {
            var on = status == "active";
            q = q.Where(w => w.IsActive == on);
        }

        var services = LengthAwarePaginator<Models.Service>.Paginate(q.OrderBy(x => x.ServiceID), 20, Request);
        foreach (var sv in services.Items)
        {
            sv.OfferingsCount = Db.ServiceOfferings.Count(o => o.ServiceID == sv.ServiceID);
        }

        return BladeView("admin.services.index", new Dictionary<string, object?> { ["services"] = services });
    }

    [HttpGet("services/create", Name = "admin.services.create")]
    public IActionResult Create()
    {
        return RedirectRoute("admin.services.index", new { dialog = "svc-add" });
    }

    [HttpPost("services", Name = "admin.services.store")]
    public IActionResult Store([FromForm] ServiceViewModel request)
    {
        if (!Validated(request, null)) return FailedValidation();

        var s = new Models.Service
        {
            ServiceName = request.ServiceName!, Description = request.Description!, IconClass = request.IconClass!,
            AdminID = Actor.Id(HttpContext, "admin")!.Value,
        };
        Db.Services.Add(s);
        Db.SaveChanges();

        return RedirectRoute("admin.services.index").WithToast(Lang.T("تمت إضافة الخدمة"), System.Net.WebUtility.HtmlEncode(Lang.T(s.ServiceName)));
    }

    [HttpGet("services/{service:int}/edit", Name = "admin.services.edit")]
    public IActionResult Edit(int service)
    {
        return RedirectRoute("admin.services.index", new { dialog = "svc-edit-" + FindOrFail(Db.Services.Find(service)).ServiceID });
    }

    [HttpPut("services/{service:int}", Name = "admin.services.update")]
    public IActionResult Update([FromForm] ServiceViewModel request, int service)
    {
        var s = FindOrFail(Db.Services.Find(service));
        if (!Validated(request, s)) return FailedValidation();

        s.ServiceName = request.ServiceName!;
        s.Description = request.Description!;
        s.IconClass = request.IconClass!;
        Db.SaveChanges();

        return RedirectRoute("admin.services.index").WithToast(Lang.T("تم حفظ الخدمة"), System.Net.WebUtility.HtmlEncode(Lang.T(s.ServiceName)));
    }

    [HttpPost("services/{service:int}/status", Name = "admin.services.status")]
    public IActionResult Status(int service)
    {
        var s = FindOrFail(Db.Services.Find(service));
        s.IsActive = !s.IsActive;
        Db.SaveChanges();

        return s.IsActive
            ? Back().WithToast(Lang.T("تمت إعادة تفعيل الخدمة"), System.Net.WebUtility.HtmlEncode(Lang.T(s.ServiceName)))
            : Back().WithToast(Lang.T("تم إيقاف الخدمة"), System.Net.WebUtility.HtmlEncode(Lang.T(s.ServiceName)) + Lang.T(" · لا طلبات أو حجوزات جديدة عليها، والقائمة تستمر حتى تنتهي"));
    }

    [HttpDelete("services/{service:int}", Name = "admin.services.destroy")]
    public IActionResult Destroy(int service)
    {
        var s = FindOrFail(Db.Services.Find(service));
        if (Db.ServiceOfferings.Any(o => o.ServiceID == s.ServiceID))
        {
            return Back().WithToast(Lang.T("تعذّر حذف الخدمة"), Lang.T("الخدمة مرتبطة بعروض مزوّدين، يمكنك إيقافها بدل الحذف."), true);
        }

        Db.Services.Remove(s);
        Db.SaveChanges();

        return RedirectRoute("admin.services.index").WithToast(Lang.T("تم حذف الخدمة"), System.Net.WebUtility.HtmlEncode(Lang.T(s.ServiceName)));
    }

    private bool Validated(ServiceViewModel request, Models.Service? s)
    {
        request.Merge();
        ModelState.Clear();
        TryValidateModel(request);
        request.Unique(ModelState, Db, s?.ServiceID);
        return ModelState.IsValid;
    }
}
