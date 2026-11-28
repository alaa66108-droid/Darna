using Darana.Models;
using Darana.Support;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.Support.Services;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Darana.Controllers.Provider;

[Route("provider"), Authenticate("provider"), EnsureActive, EnsureApproved]
public class ProfileController : Controller
{
    private readonly IConfiguration _config;

    public ProfileController(IConfiguration config) => _config = config;

    private ServiceProvider ProviderUser() => GuardUser<ServiceProvider>("provider");

    [HttpGet("profile", Name = "provider.profile")]
    public IActionResult Show()
    {
        var p = ProviderUser();
        Db.Entry(p).Collection(x => x.Portfolio).Load();
        var data = SubscriptionController.SectionData(Db, p.ServiceProviderID);
        data["p"] = p;
        return BladeView("provider.profile", data);
    }

    [HttpPut("profile", Name = "provider.profile.update")]
    public IActionResult Update([FromForm] ProviderProfileViewModel request)
    {
        var p = ProviderUser();
        request.Merge();

        ModelState.Clear();
        DaranaRequest.PersonRules(ModelState, Db, request.FirstName, request.LastName, request.Email, request.PhoneNumber, request.DOB, "ServiceProvider", p.ServiceProviderID);
        ProfessionalStepRequest.ProfessionalRules(ModelState, request.WhatsappNumber, request.YearsOfExperince, request.SocialMediaLink);
        if (!ModelState.IsValid) return FailedValidation();

        p.FirstName = request.FirstName!;
        p.LastName = request.LastName!;
        p.Email = request.Email!;
        p.PhoneNumber = request.PhoneNumber!;
        p.DOB = request.DOB!.Value;
        p.WhatsappNumber = request.WhatsappNumber!;
        p.YearsOfExperince = request.YearsOfExperince ?? 0;
        p.SocialMediaLink = request.SocialMediaLink;
        Db.SaveChanges();

        return RedirectRoute("provider.profile").WithToast(Lang.T("تم حفظ ملفك المهني"), System.Net.WebUtility.HtmlEncode(p.FullName));
    }

    [HttpPost("portfolio", Name = "provider.portfolio.store")]
    public IActionResult PortfolioStore([FromForm] PortfolioUploadViewModel request)
    {
        var p = ProviderUser();
        var have = Db.PortfolioFiles.Count(f => f.ServiceProviderID == p.ServiceProviderID);

        ModelState.Clear();
        ProfessionalStepRequest.PortfolioRules(ModelState, request.Portfolio, true, have,
            _config.GetValue("Darana:PortfolioMaxFiles", 5), _config.GetValue("Darana:PortfolioMaxKb", 10240));

        if (!ModelState.IsValid)
        {
            var names = new Dictionary<int, string>();
            var files = request.Portfolio ?? new List<IFormFile>();
            for (var i = 0; i < files.Count; i++)
            {
                names[i] = files[i]?.FileName ?? "";
            }

            return RedirectTo(Url.RouteUrl("provider.profile") + "#portfolio").WithErrors(ModelState).With("portfolio_names", names);
        }

        foreach (var file in request.Portfolio ?? new List<IFormFile>())
        {
            Portfolio.Save(Db, p.ServiceProviderID, file);
        }

        return RedirectTo(Url.RouteUrl("provider.profile") + "#portfolio").WithToast(Lang.T("تم رفع الملفات إلى معرض أعمالك"));
    }

    [HttpDelete("portfolio/{file:int}", Name = "provider.portfolio.destroy")]
    public IActionResult PortfolioDestroy(int file)
    {
        var f = FindOrFail(Db.PortfolioFiles.Find(file));
        var p = ProviderUser();
        AbortUnless(f.ServiceProviderID == p.ServiceProviderID, 404);

        if (Db.PortfolioFiles.Count(x => x.ServiceProviderID == p.ServiceProviderID) <= 1)
        {
            return Back().WithToast(Lang.T("تعذّر حذف الملف"), Lang.T("يجب أن يبقى في معرض أعمالك ملف واحد على الأقل."), true);
        }

        Portfolio.Delete(Db, f);

        return RedirectTo(Url.RouteUrl("provider.profile") + "#portfolio").WithToast(Lang.T("تم حذف الملف"), System.Net.WebUtility.HtmlEncode(f.FileName));
    }

    [HttpPut("password", Name = "provider.password")]
    public IActionResult Password([FromForm] ChangePasswordViewModel request)
    {
        var p = ProviderUser();
        ModelState.Clear();
        request.Rules(ModelState, p.Password, p.PhoneNumber, p.Email);
        if (!ModelState.IsValid) return FailedValidation();

        p.Password = BCrypt.Net.BCrypt.HashPassword(request.Password);
        Db.SaveChanges();

        return RedirectRoute("provider.profile").WithToast(Lang.T("تم تغيير كلمة المرور"));
    }

    [HttpDelete("account", Name = "provider.account.destroy")]
    public IActionResult Destroy([FromForm] ConfirmEmailViewModel request)
    {
        var p = ProviderUser();
        ModelState.Clear();
        request.Rules(ModelState, p.Email);
        if (!ModelState.IsValid) return FailedValidation();

        var err = AccountService.DeleteProvider(Db, p);
        if (err != null)
        {
            return Back().WithToast(Lang.T("تعذّر حذف الحساب"), err, true);
        }

        Actor.LogoutAll(HttpContext);
        HttpContext.Session.Clear();

        return RedirectRoute("home");
    }
}
