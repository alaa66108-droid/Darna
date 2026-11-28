using Darana.Models;
using Darana.Support;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.Support.Pagination;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Darana.Controllers.Admin;

[Route("admin"), Authenticate("admin"), EnsureActive]
public class AreaController : Controller
{
    [HttpGet("areas", Name = "admin.areas.index")]
    public IActionResult Index()
    {
        var q = Db.ServiceAreas.AsQueryable();
        var s = (Input("q") ?? "").Trim();
        if (s != "")
        {
            q = q.Where(w => w.City.Contains(s) || w.Region.Contains(s));
        }

        var areas = LengthAwarePaginator<ServiceArea>.Paginate(q.OrderBy(x => x.ServiceAreaID), 20, Request);
        foreach (var a in areas.Items)
        {
            a.OfferingsCount = Db.ServiceOfferings.Count(o => o.ServiceAreaID == a.ServiceAreaID);
        }

        return BladeView("admin.areas.index", new Dictionary<string, object?> { ["areas"] = areas });
    }

    [HttpGet("areas/create", Name = "admin.areas.create")]
    public IActionResult Create()
    {
        return RedirectRoute("admin.areas.index", new { dialog = "area-add" });
    }

    [HttpPost("areas", Name = "admin.areas.store")]
    public IActionResult Store([FromForm] AreaViewModel request)
    {
        if (!Validated(request, null)) return FailedValidation();

        var a = new ServiceArea { Region = request.Region!, City = request.City!, AdminID = Actor.Id(HttpContext, "admin")!.Value };
        Db.ServiceAreas.Add(a);
        Db.SaveChanges();

        return RedirectRoute("admin.areas.index").WithToast(Lang.T("تمت إضافة المدينة"), System.Net.WebUtility.HtmlEncode(Lang.T(a.City) + Lang.T("، ") + Lang.T(a.Region)));
    }

    [HttpGet("areas/{area:int}/edit", Name = "admin.areas.edit")]
    public IActionResult Edit(int area)
    {
        return RedirectRoute("admin.areas.index", new { dialog = "area-edit-" + FindOrFail(Db.ServiceAreas.Find(area)).ServiceAreaID });
    }

    [HttpPut("areas/{area:int}", Name = "admin.areas.update")]
    public IActionResult Update([FromForm] AreaViewModel request, int area)
    {
        var a = FindOrFail(Db.ServiceAreas.Find(area));
        if (!Validated(request, a)) return FailedValidation();

        a.Region = request.Region!;
        a.City = request.City!;
        Db.SaveChanges();

        return RedirectRoute("admin.areas.index").WithToast(Lang.T("تم حفظ المدينة"), System.Net.WebUtility.HtmlEncode(Lang.T(a.City)));
    }

    [HttpPost("areas/{area:int}/status", Name = "admin.areas.status")]
    public IActionResult Status(int area)
    {
        var a = FindOrFail(Db.ServiceAreas.Find(area));
        a.IsActive = !a.IsActive;
        Db.SaveChanges();

        return a.IsActive
            ? Back().WithToast(Lang.T("تمت إعادة تفعيل المدينة"), System.Net.WebUtility.HtmlEncode(Lang.T(a.City)) + Lang.T(" · تظهر من جديد في البحث وقوائم الاختيار"))
            : Back().WithToast(Lang.T("تم إيقاف المدينة"), System.Net.WebUtility.HtmlEncode(Lang.T(a.City)) + Lang.T(" · لا طلبات أو حجوزات جديدة فيها، والقائمة تستمر حتى تنتهي"));
    }

    [HttpDelete("areas/{area:int}", Name = "admin.areas.destroy")]
    public IActionResult Destroy(int area)
    {
        var a = FindOrFail(Db.ServiceAreas.Find(area));
        if (Db.ServiceOfferings.Any(o => o.ServiceAreaID == a.ServiceAreaID))
        {
            return Back().WithToast(Lang.T("تعذّر حذف المدينة"), Lang.T("المدينة مرتبطة بعروض مزوّدين، يمكنك إيقافها بدل الحذف."), true);
        }

        Db.ServiceAreas.Remove(a);
        Db.SaveChanges();

        return RedirectRoute("admin.areas.index").WithToast(Lang.T("تم حذف المدينة"), System.Net.WebUtility.HtmlEncode(Lang.T(a.City)));
    }

    private bool Validated(AreaViewModel request, ServiceArea? a)
    {
        request.Merge();
        ModelState.Clear();
        TryValidateModel(request);
        request.Unique(ModelState, Db, a?.ServiceAreaID);
        return ModelState.IsValid;
    }
}
