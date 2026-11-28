using Darana.Models;
using Darana.Support;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Darana.Controllers.Admin;

[Route("admin"), Authenticate("admin"), EnsureActive]
public class PlanController : Controller
{
    [HttpPost("plans/{plan:int}/status", Name = "admin.plans.status")]
    public IActionResult Status(int plan)
    {
        var pl = FindOrFail(Db.SubscriptionPlans.Find(plan));
        pl.IsActive = !pl.IsActive;
        Db.SaveChanges();

        return Back().WithToast(pl.IsActive ? Lang.T("تمت إعادة تفعيل الباقة") : Lang.T("أُوقفت الباقة عن الاشتراكات الجديدة"), System.Net.WebUtility.HtmlEncode(Lang.T(pl.PlanName)));
    }

    [HttpGet("plans/{plan:int}/subscribers", Name = "admin.plans.subscribers")]
    public IActionResult Subscribers(int plan)
    {
        var pl = FindOrFail(Db.SubscriptionPlans.Find(plan));
        var subs = Db.Subscriptions.Include(s => s.Provider).Include(s => s.Payment).Include(s => s.Plan)
            .Where(s => s.SubscriptionPlanID == pl.SubscriptionPlanID).OrderByDescending(s => s.StartDate).ToList()
            .Where(s => s.SubscriptionStatus != "Pending" || s.Payment?.PaymentStatus == "Paid").ToList();

        return BladeView("admin.plans.subscribers", new Dictionary<string, object?> { ["pl"] = pl, ["subs"] = subs });
    }

    [HttpGet("plans", Name = "admin.plans.index")]
    public IActionResult Index()
    {
        var plans = Db.SubscriptionPlans.OrderBy(p => p.Duration).ToList();
        foreach (var pl in plans)
        {
            pl.SubscriptionsCount = Db.Subscriptions.Count(s => s.SubscriptionPlanID == pl.SubscriptionPlanID);
        }

        return BladeView("admin.plans.index", new Dictionary<string, object?> { ["plans"] = plans });
    }

    [HttpGet("plans/create", Name = "admin.plans.create")]
    public IActionResult Create()
    {
        return RedirectRoute("admin.plans.index", new { dialog = "plan-add" });
    }

    [HttpPost("plans", Name = "admin.plans.store")]
    public IActionResult Store([FromForm] PlanViewModel request)
    {
        if (!Validated(request, null)) return FailedValidation();

        var pl = new SubscriptionPlan
        {
            PlanName = request.PlanName!, Description = request.Description!, Price = request.Price!.Value, Duration = request.Duration!.Value,
            AdminID = Actor.Id(HttpContext, "admin")!.Value,
        };
        Db.SubscriptionPlans.Add(pl);
        Db.SaveChanges();

        return RedirectRoute("admin.plans.index").WithToast(Lang.T("تمت إضافة الباقة"), System.Net.WebUtility.HtmlEncode(Lang.T(pl.PlanName)));
    }

    [HttpGet("plans/{plan:int}/edit", Name = "admin.plans.edit")]
    public IActionResult Edit(int plan)
    {
        return RedirectRoute("admin.plans.index", new { dialog = "plan-edit-" + FindOrFail(Db.SubscriptionPlans.Find(plan)).SubscriptionPlanID });
    }

    [HttpPut("plans/{plan:int}", Name = "admin.plans.update")]
    public IActionResult Update([FromForm] PlanViewModel request, int plan)
    {
        var pl = FindOrFail(Db.SubscriptionPlans.Find(plan));
        if (!Validated(request, pl)) return FailedValidation();

        pl.PlanName = request.PlanName!;
        pl.Description = request.Description!;
        pl.Price = request.Price!.Value;
        pl.Duration = request.Duration!.Value;
        Db.SaveChanges();

        return RedirectRoute("admin.plans.index").WithToast(Lang.T("تم حفظ الباقة"), System.Net.WebUtility.HtmlEncode(Lang.T(pl.PlanName)) + Lang.T(" · يُطبَّق السعر الجديد على الاشتراكات القادمة"));
    }

    [HttpDelete("plans/{plan:int}", Name = "admin.plans.destroy")]
    public IActionResult Destroy(int plan)
    {
        var pl = FindOrFail(Db.SubscriptionPlans.Find(plan));
        if (Db.Subscriptions.Any(s => s.SubscriptionPlanID == pl.SubscriptionPlanID))
        {
            pl.IsActive = false;
            Db.SaveChanges();
            var now = Db.Subscriptions.Count(s => s.SubscriptionPlanID == pl.SubscriptionPlanID && s.SubscriptionStatus == "Active");

            return RedirectRoute("admin.plans.index").WithToast(Lang.T("أُوقفت الباقة عن الاشتراكات الجديدة"),
                System.Net.WebUtility.HtmlEncode(Lang.T(pl.PlanName)) + " · " + (now > 0 ? Lang.T("عليها ") + Fmt.Count(now, "subscriber") + Lang.T(" حاليًا، ويبقى اشتراكهم حتى ينتهي") : Lang.T("لا يمكن حذفها لأن لها سجل اشتراكات سابقة")));
        }

        Db.SubscriptionPlans.Remove(pl);
        Db.SaveChanges();

        return RedirectRoute("admin.plans.index").WithToast(Lang.T("تم حذف الباقة"), System.Net.WebUtility.HtmlEncode(Lang.T(pl.PlanName)));
    }

    private bool Validated(PlanViewModel request, SubscriptionPlan? pl)
    {
        request.Merge();
        ModelState.Clear();
        TryValidateModel(request);
        request.Unique(ModelState, Db, pl?.SubscriptionPlanID);
        return ModelState.IsValid;
    }
}
