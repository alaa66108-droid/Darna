using Darana.Support;
using Darana.Support.Middleware;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Darana.Controllers.Admin;

[Route("admin"), Authenticate("admin"), EnsureActive]
public class AccountController : Controller
{
    private Models.Admin AdminUser() => GuardUser<Models.Admin>("admin");

    [HttpGet("account", Name = "admin.account")]
    public IActionResult Show()
    {
        return BladeView("admin.account", new Dictionary<string, object?> { ["a"] = AdminUser() });
    }

    [HttpPut("account", Name = "admin.account.update")]
    public IActionResult Update([FromForm] AdminAccountViewModel request)
    {
        var a = AdminUser();
        request.Merge();

        ModelState.Clear();
        DaranaRequest.PersonRules(ModelState, Db, request.FirstName, request.LastName, request.Email, request.PhoneNumber, request.DOB, "Admin", a.AdminID, true, false);
        if (string.IsNullOrEmpty(request.JobTitle)) ModelState.AddModelError("jobTitle", Lang.T("أدخل المسمى الوظيفي."));
        else if (request.JobTitle.Length < 2 || request.JobTitle.Length > 80) ModelState.AddModelError("jobTitle", Lang.T("المسمى الوظيفي بين 2 و80 حرفًا."));
        if (!ModelState.IsValid) return FailedValidation();

        a.FirstName = request.FirstName!;
        a.LastName = request.LastName!;
        a.Email = request.Email!;
        a.PhoneNumber = request.PhoneNumber!;
        a.DOB = request.DOB!.Value;
        a.JobTitle = request.JobTitle!;
        Db.SaveChanges();

        return RedirectRoute("admin.account").WithToast(Lang.T("تم حفظ بيانات الحساب"));
    }

    [HttpPut("account/password", Name = "admin.account.password")]
    public IActionResult Password([FromForm] ChangePasswordViewModel request)
    {
        var a = AdminUser();
        ModelState.Clear();
        request.Rules(ModelState, a.Password, a.PhoneNumber, a.Email);
        if (!ModelState.IsValid) return FailedValidation();

        a.Password = BCrypt.Net.BCrypt.HashPassword(request.Password);
        Db.SaveChanges();

        return RedirectRoute("admin.account").WithToast(Lang.T("تم تغيير كلمة المرور"));
    }
}
