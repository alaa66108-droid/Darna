using System.Text.RegularExpressions;
using Darana.Models;
using Darana.Support;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.Support.Pagination;
using Darana.Support.Services;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Darana.Controllers.Admin;

[Route("admin"), Authenticate("admin"), EnsureActive]
public class ProviderController : Controller
{
    public static readonly Dictionary<string, string> STATUSES = new() { ["Pending"] = "بانتظار الاعتماد", ["Approved"] = "معتمد", ["Rejected"] = "مرفوض" };

    private readonly IConfiguration _config;

    public ProviderController(IConfiguration config) => _config = config;

    public static readonly Dictionary<string, string> SORTS = new() { ["rating_desc"] = "الأعلى تقييمًا", ["rating_asc"] = "الأقل تقييمًا", ["newest"] = "الأحدث تسجيلًا" };

    public const int MIN_RATINGS = 10;

    private LengthAwarePaginator<ServiceProvider> ByRating(IQueryable<ServiceProvider> q, bool desc)
    {
        var all = q.OrderByDescending(w => w.ServiceProviderID).ToList();
        var ratings = ProviderSearch.Ratings(Db, all.Select(p => p.ServiceProviderID).ToList());
        RatingStats Of(ServiceProvider p) => ratings.TryGetValue(p.ServiceProviderID, out var r) ? r : new RatingStats();
        var rated = all.Where(p => Of(p).Count >= MIN_RATINGS).ToList();
        var rest = all.Where(p => Of(p).Count < MIN_RATINGS).ToList();
        rated = (desc ? rated.OrderByDescending(p => Of(p).Avg) : rated.OrderBy(p => Of(p).Avg)).ThenByDescending(p => Of(p).Count).ToList();
        var list = rated.Concat(rest).ToList();
        var page = Math.Max(1, QueryInt("page"));

        return new LengthAwarePaginator<ServiceProvider>(list.Skip((page - 1) * 15).Take(15).ToList(), list.Count, 15, page, Request.PathBase + Request.Path, Request.Query);
    }

    [HttpGet("providers", Name = "admin.providers.index")]
    public IActionResult Index()
    {
        var q = Db.ServiceProviders.Include(p => p.Offerings.Where(o => o.IsActive)).ThenInclude(o => o.Area).AsQueryable();
        var s = (Input("q") ?? "").Trim();
        if (s != "")
        {
            var numeric = Regex.IsMatch(s, @"^[\d\s+]{3,}$");
            var phone = numeric ? Fmt.NormalisePhone(s) : "";
            var isId = Regex.IsMatch(s, @"^(SP-?)?\d+$", RegexOptions.IgnoreCase);
            var id = isId ? int.Parse(Regex.Replace(s, @"\D", "")) : -1;
            q = q.Where(w => w.FirstName.Contains(s) || w.LastName.Contains(s) || w.Email.Contains(s)
                || (numeric && w.PhoneNumber.Contains(phone)) || w.ServiceProviderID == id);
        }

        var status = Input("status");
        if (status != null && STATUSES.ContainsKey(status))
        {
            q = q.Where(w => w.ApprovalStatus == status);
        }

        var sortIn = Input("sort");
        var sort = sortIn != null && SORTS.ContainsKey(sortIn) ? sortIn : null;
        LengthAwarePaginator<ServiceProvider> providers;
        if (sort == "newest")
        {
            providers = LengthAwarePaginator<ServiceProvider>.Paginate(q.OrderByDescending(w => w.RegistrationDate).ThenByDescending(w => w.ServiceProviderID), 15, Request);
        }
        else if (sort != null)
        {
            providers = ByRating(q, sort == "rating_desc");
        }
        else
        {
            providers = LengthAwarePaginator<ServiceProvider>.Paginate(
                q.OrderBy(w => w.ApprovalStatus == "Pending" ? 0 : 1).ThenByDescending(w => w.ServiceProviderID), 15, Request);
        }
        foreach (var p in providers.Items)
        {
            p.PortfolioCount = Db.PortfolioFiles.Count(f => f.ServiceProviderID == p.ServiceProviderID);
        }

        var ids = providers.Items.Select(p => p.ServiceProviderID).ToList();
        return BladeView("admin.providers.index", new Dictionary<string, object?>
        {
            ["providers"] = providers,
            ["ratings"] = ProviderSearch.Ratings(Db, ids),
            ["visible"] = ProviderSearch.Visible(Db).Where(p => (ids.Count > 0 ? ids : new List<int> { 0 }).Contains(p.ServiceProviderID)).Select(p => p.ServiceProviderID).ToList(),
        });
    }

    [HttpGet("providers/{provider:int}", Name = "admin.providers.show")]
    public IActionResult Show(int provider)
    {
        var p = FindOrFail(Db.ServiceProviders.Include(x => x.Portfolio).Include(x => x.Offerings.Where(o => o.IsActive)).ThenInclude(o => o.Service)
            .Include(x => x.Offerings).ThenInclude(o => o.Area).Include(x => x.Admin).FirstOrDefault(x => x.ServiceProviderID == provider));

        return BladeView("admin.providers.show", new Dictionary<string, object?>
        {
            ["p"] = p,
            ["rating"] = ProviderSearch.Rating(Db, p.ServiceProviderID),
            ["subs"] = Db.Subscriptions.Include(s => s.Plan).Include(s => s.Payment).Where(s => s.ServiceProviderID == p.ServiceProviderID).OrderByDescending(s => s.StartDate).ToList(),
            ["visible"] = ProviderSearch.IsVisible(Db, p.ServiceProviderID),
        });
    }

    [HttpGet("providers/create", Name = "admin.providers.create")]
    public IActionResult Create()
    {
        return BladeView("admin.providers.form", new Dictionary<string, object?> { ["p"] = new ServiceProvider() });
    }

    [HttpPost("providers", Name = "admin.providers.store")]
    public IActionResult Store([FromForm] AdminProviderViewModel request)
    {
        request.Merge();
        ModelState.Clear();
        request.StoreRules(ModelState, Db);
        if (!ModelState.IsValid) return FailedValidation();

        ServiceProvider p;
        using (var tx = Db.Database.BeginTransaction())
        {
            p = new ServiceProvider
            {
                FirstName = request.FirstName!, LastName = request.LastName!, Email = request.Email!, PhoneNumber = request.PhoneNumber!, DOB = request.DOB!.Value,
                WhatsappNumber = request.WhatsappNumber!, YearsOfExperince = request.YearsOfExperince ?? 0,
                SocialMediaLink = request.SocialMediaLink,
                Password = BCrypt.Net.BCrypt.HashPassword(request.Password), RegistrationDate = DateTime.Now, AccountStatus = "Active",
                ApprovalStatus = "Approved", AdminID = Actor.Id(HttpContext, "admin"),
            };
            Db.ServiceProviders.Add(p);
            Db.SaveChanges();

            foreach (var f in request.Portfolio ?? new List<IFormFile>())
            {
                Portfolio.Save(Db, p.ServiceProviderID, f);
            }

            tx.Commit();
        }

        return RedirectRoute("admin.providers.show", new { provider = p.ServiceProviderID }).WithToast(Lang.T("تم إنشاء حساب المزوّد معتمدًا"), System.Net.WebUtility.HtmlEncode(p.FullName) + " · " + p.Ref);
    }

    [HttpGet("providers/{provider:int}/edit", Name = "admin.providers.edit")]
    public IActionResult Edit(int provider)
    {
        return BladeView("admin.providers.form", new Dictionary<string, object?> { ["p"] = FindOrFail(Db.ServiceProviders.Find(provider)) });
    }

    [HttpPut("providers/{provider:int}", Name = "admin.providers.update")]
    public IActionResult Update([FromForm] AdminProviderViewModel request, int provider)
    {
        var p = FindOrFail(Db.ServiceProviders.Find(provider));
        request.Merge();
        ModelState.Clear();
        request.UpdateRules(ModelState, Db, p.ServiceProviderID);
        if (!ModelState.IsValid) return FailedValidation();

        p.FirstName = request.FirstName!;
        p.LastName = request.LastName!;
        p.Email = request.Email!;
        p.PhoneNumber = request.PhoneNumber!;
        p.DOB = request.DOB!.Value;
        p.WhatsappNumber = request.WhatsappNumber!;
        p.YearsOfExperince = request.YearsOfExperince ?? 0;
        p.SocialMediaLink = request.SocialMediaLink;
        p.AccountStatus = request.AccountStatus!;
        if (!string.IsNullOrEmpty(request.Password))
        {
            p.Password = BCrypt.Net.BCrypt.HashPassword(request.Password);
        }

        Db.SaveChanges();

        return RedirectRoute("admin.providers.show", new { provider = p.ServiceProviderID }).WithToast(Lang.T("تم حفظ بيانات المزوّد"), System.Net.WebUtility.HtmlEncode(p.FullName));
    }

    [HttpPost("providers/{provider:int}/approve", Name = "admin.providers.approve")]
    public IActionResult Approve(int provider)
    {
        return Decide(FindOrFail(Db.ServiceProviders.Find(provider)), "Approved");
    }

    [HttpPost("providers/{provider:int}/reject", Name = "admin.providers.reject")]
    public IActionResult Reject(int provider)
    {
        return Decide(FindOrFail(Db.ServiceProviders.Find(provider)), "Rejected");
    }

    private IActionResult Decide(ServiceProvider p, string status)
    {
        p.ApprovalStatus = status;
        p.AdminID = Actor.Id(HttpContext, "admin");
        Db.SaveChanges();

        var ok = status == "Approved";
        Mailer.Send(p.Email, ok ? "تم اعتماد حسابك" : "لم يُعتمد حسابك", new[]
        {
            "أهلًا " + p.FirstName + "،",
            ok ? "تم اعتماد حسابك كمزوّد خدمة في دارنا. سجّل دخولك واشترك في باقة ليظهر عرضك للملّاك: " + Url.RouteUrl("login", null, Request.Scheme)
               : "لم تُعتمد بياناتك. تواصل معنا لمعرفة السبب: " + _config["Darana:SupportEmail"],
            "حالة الحساب: " + SignedUrl.SignedRoute(Url, "register.provider.status", new { provider = p.ServiceProviderID }),
        });

        return Back().WithToast(ok ? Lang.T("تم اعتماد ") + p.FullName : Lang.T("تم رفض ") + p.FullName, Lang.T("أُرسل إشعار إلى <bdi>") + System.Net.WebUtility.HtmlEncode(p.Email) + "</bdi>", !ok);
    }

    [HttpPost("providers/{provider:int}/status", Name = "admin.providers.status")]
    public IActionResult Status(int provider)
    {
        var p = FindOrFail(Db.ServiceProviders.Find(provider));
        p.AccountStatus = p.AccountStatus == "Active" ? "Suspended" : "Active";
        Db.SaveChanges();

        return Back().WithToast(p.AccountStatus == "Active" ? Lang.T("تم تفعيل الحساب") : Lang.T("تم إيقاف الحساب"), System.Net.WebUtility.HtmlEncode(p.FullName));
    }

    [HttpDelete("providers/{provider:int}", Name = "admin.providers.destroy")]
    public IActionResult Destroy(int provider)
    {
        var p = FindOrFail(Db.ServiceProviders.Find(provider));
        var name = p.FullName;
        var err = AccountService.DeleteProvider(Db, p);
        if (err != null)
        {
            return Back().WithToast(Lang.T("تعذّر حذف الحساب"), err, true);
        }

        return RedirectRoute("admin.providers.index").WithToast(Lang.T("تم حذف حساب المزوّد"), System.Net.WebUtility.HtmlEncode(name));
    }

}
