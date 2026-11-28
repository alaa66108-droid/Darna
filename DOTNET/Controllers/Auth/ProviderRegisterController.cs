using Darana.Models;
using Darana.Support;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Darana.Controllers.Auth;

public class ProviderRegisterController : Controller
{
    [HttpGet("/register/provider", Name = "register.provider"), RedirectIfAuthenticated]
    public IActionResult Account()
    {
        return BladeView("auth.register-account", new Dictionary<string, object?>
        {
            ["type"] = "provider",
            ["data"] = HttpContext.Session.Get<Dictionary<string, string?>>("reg_provider") ?? new Dictionary<string, string?>(),
        });
    }

    [HttpPost("/register/provider", Name = "register.provider.store"), RedirectIfAuthenticated]
    public IActionResult AccountStore([FromForm] AccountStepRequest request)
    {
        if (!ValidateRequest(request, ms => request.Rules(ms, Db))) return FailedValidation();

        var d = new Dictionary<string, string?>
        {
            ["firstName"] = request.FirstName,
            ["lastName"] = request.LastName,
            ["email"] = request.Email,
            ["phoneNumber"] = request.PhoneNumber,
            ["DOB"] = request.DOB?.ToString("yyyy-MM-dd"),
        };
        d["password"] = BCrypt.Net.BCrypt.HashPassword(request.Password);
        HttpContext.Session.Put("reg_provider", d);

        return RedirectRoute("register.provider.professional");
    }

    [HttpGet("/register/provider/professional", Name = "register.provider.professional"), RedirectIfAuthenticated]
    public IActionResult Professional()
    {
        var d = HttpContext.Session.Get<Dictionary<string, string?>>("reg_provider");
        if (d == null)
        {
            return RedirectRoute("register.provider");
        }

        return BladeView("auth.register-professional", new Dictionary<string, object?> { ["phone"] = d["phoneNumber"] });
    }

    [HttpPost("/register/provider/professional", Name = "register.provider.professional.store"), RedirectIfAuthenticated]
    public IActionResult ProfessionalStore([FromForm] ProfessionalStepRequest request)
    {
        if (!ValidateRequest(request, ms => request.Rules(ms))) return FailedValidation();

        var d = HttpContext.Session.Get<Dictionary<string, string?>>("reg_provider");
        if (d == null)
        {
            return RedirectRoute("register.provider");
        }

        if (Actor.EmailTaken(Db, d["email"]!) || Actor.PhoneTaken(Db, d["phoneNumber"]!))
        {
            return RedirectRoute("register.provider").WithInput(d.Where(x => x.Key != "password").ToDictionary(x => x.Key, x => x.Value))
                .WithErrors(Actor.EmailTaken(Db, d["email"]!)
                    ? new Dictionary<string, string> { ["email"] = Lang.T("البريد الإلكتروني مسجّل مسبقًا.") }
                    : new Dictionary<string, string> { ["phoneNumber"] = Lang.T("رقم الجوال مسجّل مسبقًا.") });
        }

        ServiceProvider provider;
        using (var tx = Db.Database.BeginTransaction())
        {
            var p = new ServiceProvider
            {
                FirstName = d["firstName"]!,
                LastName = d["lastName"]!,
                Email = d["email"]!,
                PhoneNumber = d["phoneNumber"]!,
                DOB = DateTime.Parse(d["DOB"]!),
                Password = d["password"]!,
                WhatsappNumber = request.WhatsappNumber!,
                YearsOfExperince = request.YearsOfExperince ?? 0,
                SocialMediaLink = request.SocialMediaLink,
                RegistrationDate = DateTime.Now,
                AccountStatus = "Active",
                ApprovalStatus = "Pending",
                AdminID = null,
            };
            Db.ServiceProviders.Add(p);
            Db.SaveChanges();

            foreach (var file in request.Portfolio ?? new List<IFormFile>())
            {
                Portfolio.Save(Db, p.ServiceProviderID, file);
            }

            tx.Commit();
            provider = p;
        }

        HttpContext.Session.Forget("reg_provider");
        HttpContext.Session.Put("submitted_provider", provider.ServiceProviderID);

        Mailer.Send(provider.Email, "تم استلام طلب الاعتماد", new[]
        {
            "أهلًا " + provider.FirstName + "،",
            "وصلت بياناتك ومعرض أعمالك إلى إدارة دارنا، وسنراسلك فور اكتمال المراجعة.",
            "حالة حسابك: " + SignedUrl.SignedRoute(Url, "register.provider.status", new { provider = provider.ServiceProviderID }),
        });

        return RedirectRoute("register.provider.submitted");
    }

    [HttpGet("/register/provider/submitted", Name = "register.provider.submitted")]
    public IActionResult Submitted()
    {
        var id = HttpContext.Session.Get<int?>("submitted_provider");
        var p = id == null ? null : Db.ServiceProviders.Find(id.Value);
        if (p == null)
        {
            return RedirectRoute("login");
        }

        return BladeView("auth.provider-status", new Dictionary<string, object?> { ["p"] = p, ["submitted"] = true });
    }

    [HttpGet("/register/provider/status/{provider:int}", Name = "register.provider.status"), ValidateSignature]
    public IActionResult Status(int provider)
    {
        var p = FindOrFail(Db.ServiceProviders.Find(provider));
        return BladeView("auth.provider-status", new Dictionary<string, object?> { ["p"] = p, ["submitted"] = false });
    }
}
