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
public class OwnerController : Controller
{
    [HttpGet("owners", Name = "admin.owners.index")]
    public IActionResult Index()
    {
        var q = Db.HomeOwners.Include(o => o.Addresses).AsQueryable();
        var s = (Input("q") ?? "").Trim();
        if (s != "")
        {
            var numeric = Regex.IsMatch(s, @"^[\d\s+]{3,}$");
            var phone = numeric ? Fmt.NormalisePhone(s) : "";
            q = q.Where(w => w.FirstName.Contains(s) || w.LastName.Contains(s) || w.Email.Contains(s) || (numeric && w.PhoneNumber.Contains(phone)));
        }

        var status = Input("status");
        if (status is "Active" or "Suspended")
        {
            q = q.Where(w => w.AccountStatus == status);
        }

        var owners = LengthAwarePaginator<HomeOwner>.Paginate(q.OrderByDescending(x => x.HomeOwnerID), 15, Request);
        foreach (var o in owners.Items)
        {
            o.ProjectsCount = Db.Projects.Count(p => p.HomeOwnerID == o.HomeOwnerID && p.ProjectStatus != "Deleted");
        }

        return BladeView("admin.owners.index", new Dictionary<string, object?> { ["owners"] = owners });
    }

    [HttpGet("owners/create", Name = "admin.owners.create")]
    public IActionResult Create()
    {
        return BladeView("admin.owners.form", new Dictionary<string, object?> { ["o"] = new HomeOwner(), ["regions"] = ServiceArea.Regions(Db) });
    }

    [HttpPost("owners", Name = "admin.owners.store")]
    public IActionResult Store([FromForm] AdminOwnerViewModel request)
    {
        Normalise(request);
        ModelState.Clear();
        request.StoreRules(ModelState, Db);
        if (!ModelState.IsValid) return FailedValidation();

        HomeOwner o;
        using (var tx = Db.Database.BeginTransaction())
        {
            o = new HomeOwner
            {
                FirstName = request.FirstName!, LastName = request.LastName!, Email = request.Email!, PhoneNumber = request.PhoneNumber!,
                DOB = request.DOB!.Value, AccountStatus = request.AccountStatus!,
                Password = BCrypt.Net.BCrypt.HashPassword(request.Password), RegistrationDate = DateTime.Now, AdminID = Actor.Id(HttpContext, "admin"),
            };
            Db.HomeOwners.Add(o);
            Db.SaveChanges();

            Db.Addresses.Add(new Address
            {
                Region = request.Region!, City = request.City!, District = request.District!, Street = request.Street!, PostalCode = request.PostalCode!,
                HomeOwnerID = o.HomeOwnerID,
            });
            Db.SaveChanges();
            tx.Commit();
        }

        return RedirectRoute("admin.owners.index").WithToast(Lang.T("تم إنشاء حساب المالك"), System.Net.WebUtility.HtmlEncode(o.FullName));
    }

    [HttpGet("owners/{owner:int}/edit", Name = "admin.owners.edit")]
    public IActionResult Edit(int owner)
    {
        return BladeView("admin.owners.form", new Dictionary<string, object?> { ["o"] = FindOrFail(Db.HomeOwners.Find(owner)), ["regions"] = ServiceArea.Regions(Db) });
    }

    [HttpPut("owners/{owner:int}", Name = "admin.owners.update")]
    public IActionResult Update([FromForm] AdminOwnerViewModel request, int owner)
    {
        var o = FindOrFail(Db.HomeOwners.Find(owner));
        Normalise(request);
        ModelState.Clear();
        request.UpdateRules(ModelState, Db, o.HomeOwnerID);
        if (!ModelState.IsValid) return FailedValidation();

        o.FirstName = request.FirstName!;
        o.LastName = request.LastName!;
        o.Email = request.Email!;
        o.PhoneNumber = request.PhoneNumber!;
        o.DOB = request.DOB!.Value;
        o.AccountStatus = request.AccountStatus!;
        if (!string.IsNullOrEmpty(request.Password))
        {
            o.Password = BCrypt.Net.BCrypt.HashPassword(request.Password);
        }

        Db.SaveChanges();

        return RedirectRoute("admin.owners.index").WithToast(Lang.T("تم حفظ بيانات المالك"), System.Net.WebUtility.HtmlEncode(o.FullName));
    }

    [HttpPost("owners/{owner:int}/status", Name = "admin.owners.status")]
    public IActionResult Status(int owner)
    {
        var o = FindOrFail(Db.HomeOwners.Find(owner));
        o.AccountStatus = o.AccountStatus == "Active" ? "Suspended" : "Active";
        Db.SaveChanges();

        return Back().WithToast(o.AccountStatus == "Active" ? Lang.T("تم تفعيل الحساب") : Lang.T("تم إيقاف الحساب"), System.Net.WebUtility.HtmlEncode(o.FullName));
    }

    [HttpDelete("owners/{owner:int}", Name = "admin.owners.destroy")]
    public IActionResult Destroy(int owner)
    {
        var o = FindOrFail(Db.HomeOwners.Find(owner));
        var name = o.FullName;
        var err = AccountService.DeleteOwner(Db, o);
        if (err != null)
        {
            return Back().WithToast(Lang.T("تعذّر حذف الحساب"), err, true);
        }

        return RedirectRoute("admin.owners.index").WithToast(Lang.T("تم حذف حساب المالك"), System.Net.WebUtility.HtmlEncode(name) + Lang.T(" · أُخفيت بياناته وبقيت طلباته وتقييماته"));
    }

    private static void Normalise(AdminOwnerViewModel request) => request.Merge();
}
