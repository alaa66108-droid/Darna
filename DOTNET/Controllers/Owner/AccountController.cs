using Darana.Models;
using Darana.Support;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.Support.Services;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Darana.Controllers.Owner;

[Route("owner"), Authenticate("owner"), EnsureActive]
public class AccountController : Controller
{
    private HomeOwner OwnerUser() => GuardUser<HomeOwner>("owner");

    [HttpGet("account", Name = "owner.account")]
    public IActionResult Show()
    {
        var o = OwnerUser();
        var addresses = Db.Addresses.Where(a => a.HomeOwnerID == o.HomeOwnerID)
            .Select(a => new { a, n = a.Projects.Count }).ToList()
            .Select(x => { x.a.ProjectsCount = x.n; return x.a; }).ToList();
        var editId = QueryInt("edit");
        var edit = editId != 0 ? addresses.FirstOrDefault(a => a.AddressID == editId) : null;

        return BladeView("owner.account", new Dictionary<string, object?>
        {
            ["o"] = o, ["addresses"] = addresses, ["edit"] = edit, ["regions"] = ServiceArea.Regions(Db),
        });
    }

    [HttpPut("account", Name = "owner.account.update")]
    public IActionResult Update([FromForm] PersonViewModel request)
    {
        var o = OwnerUser();
        request.Merge();
        ModelState.Clear();
        DaranaRequest.PersonRules(ModelState, Db, request.FirstName, request.LastName, request.Email, request.PhoneNumber, request.DOB, "HomeOwner", o.HomeOwnerID);
        if (!ModelState.IsValid) return FailedValidation();

        o.FirstName = request.FirstName!;
        o.LastName = request.LastName!;
        o.Email = request.Email!;
        o.PhoneNumber = request.PhoneNumber!;
        o.DOB = request.DOB!.Value;
        Db.SaveChanges();

        return RedirectRoute("owner.account").WithToast(Lang.T("تم حفظ بيانات الحساب"), System.Net.WebUtility.HtmlEncode(o.FullName));
    }

    [HttpPut("account/password", Name = "owner.account.password")]
    public IActionResult Password([FromForm] ChangePasswordViewModel request)
    {
        var o = OwnerUser();
        ModelState.Clear();
        request.Rules(ModelState, o.Password, o.PhoneNumber, o.Email);
        if (!ModelState.IsValid) return FailedValidation();

        o.Password = BCrypt.Net.BCrypt.HashPassword(request.Password);
        Db.SaveChanges();

        return RedirectRoute("owner.account").WithToast(Lang.T("تم تغيير كلمة المرور"));
    }

    [HttpPost("/owner/addresses", Name = "owner.addresses.store")]
    public IActionResult AddressStore([FromForm] AddressRequest request)
    {
        if (!ValidateRequest(request, ms => request.Rules(ms, Db))) return FailedValidation();

        var v = request.Validated();
        var a = new Address
        {
            Region = v["region"], City = v["city"], District = v["district"], Street = v["street"], PostalCode = v["postalCode"],
            HomeOwnerID = OwnerUser().HomeOwnerID,
        };
        Db.Addresses.Add(a);
        Db.SaveChanges();

        return RedirectTo(Url.RouteUrl("owner.account") + "#addresses").WithToast(Lang.T("تمت إضافة العنوان"), System.Net.WebUtility.HtmlEncode(a.Line1));
    }

    [HttpPut("/owner/addresses/{address:int}", Name = "owner.addresses.update")]
    public IActionResult AddressUpdate([FromForm] AddressRequest request, int address)
    {
        var addr = FindOrFail(Db.Addresses.Find(address));
        if (!ValidateRequest(request, ms => request.Rules(ms, Db))) return FailedValidation();

        AbortUnless(addr.HomeOwnerID == OwnerUser().HomeOwnerID, 404);

        var live = Db.Projects.Any(p => p.AddressID == addr.AddressID && p.ProjectStatus == "Active"
            && p.Requests.Any(r => new[] { "Pending", "Accepted", "In Progress" }.Contains(r.ServiceStatus)));
        if (live && request.City != addr.City)
        {
            return Back().WithInput(Request.Form).WithErrors(new Dictionary<string, string> { ["city"] = Lang.T("لا يمكن تغيير مدينة عنوان مشروع فيه خدمات قائمة.") });
        }

        var v = request.Validated();
        addr.Region = v["region"]; addr.City = v["city"]; addr.District = v["district"]; addr.Street = v["street"]; addr.PostalCode = v["postalCode"];
        Db.SaveChanges();

        return RedirectTo(Url.RouteUrl("owner.account") + "#addresses").WithToast(Lang.T("تم حفظ العنوان"), System.Net.WebUtility.HtmlEncode(addr.Line1));
    }

    [HttpDelete("/owner/addresses/{address:int}", Name = "owner.addresses.destroy")]
    public IActionResult AddressDestroy(int address)
    {
        var addr = FindOrFail(Db.Addresses.Find(address));
        var o = OwnerUser();
        AbortUnless(addr.HomeOwnerID == o.HomeOwnerID, 404);

        if (Db.Projects.Any(p => p.AddressID == addr.AddressID))
        {
            return Back().WithToast(Lang.T("تعذّر حذف العنوان"), Lang.T("هذا العنوان مستخدم في مشروع، يمكنك تعديله فقط."), true);
        }

        if (Db.Addresses.Count(a => a.HomeOwnerID == o.HomeOwnerID) <= 1)
        {
            return Back().WithToast(Lang.T("تعذّر حذف العنوان"), Lang.T("يجب أن يبقى لديك عنوان واحد على الأقل."), true);
        }

        Db.Addresses.Remove(addr);
        Db.SaveChanges();

        return RedirectTo(Url.RouteUrl("owner.account") + "#addresses").WithToast(Lang.T("تم حذف العنوان"));
    }

    [HttpDelete("account", Name = "owner.account.destroy")]
    public IActionResult Destroy([FromForm] ConfirmEmailViewModel request)
    {
        var o = OwnerUser();
        ModelState.Clear();
        request.Rules(ModelState, o.Email);
        if (!ModelState.IsValid) return FailedValidation();

        var err = AccountService.DeleteOwner(Db, o);
        if (err != null)
        {
            return Back().WithToast(Lang.T("تعذّر حذف الحساب"), err, true);
        }

        Actor.LogoutAll(HttpContext);
        HttpContext.Session.Clear();

        return RedirectRoute("home");
    }
}
