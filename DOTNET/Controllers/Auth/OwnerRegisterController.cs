using Darana.Models;
using Darana.Support;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Darana.Controllers.Auth;

public class OwnerRegisterController : Controller
{
    [HttpGet("/register/owner", Name = "register.owner"), RedirectIfAuthenticated]
    public IActionResult Account()
    {
        return BladeView("auth.register-account", new Dictionary<string, object?>
        {
            ["type"] = "owner",
            ["data"] = HttpContext.Session.Get<Dictionary<string, string?>>("reg_owner") ?? new Dictionary<string, string?>(),
        });
    }

    [HttpPost("/register/owner", Name = "register.owner.store"), RedirectIfAuthenticated]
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
        HttpContext.Session.Put("reg_owner", d);

        return RedirectRoute("register.owner.address");
    }

    [HttpGet("/register/owner/address", Name = "register.owner.address"), RedirectIfAuthenticated]
    public IActionResult Address()
    {
        if (HttpContext.Session.Get<Dictionary<string, string?>>("reg_owner") == null)
        {
            return RedirectRoute("register.owner");
        }

        return BladeView("auth.register-address", new Dictionary<string, object?>
        {
            ["regions"] = ServiceArea.Regions(Db),
            ["data"] = HttpContext.Session.Get<Dictionary<string, string?>>("reg_owner_address") ?? new Dictionary<string, string?>(),
        });
    }

    [HttpPost("/register/owner/address", Name = "register.owner.address.store"), RedirectIfAuthenticated]
    public IActionResult AddressStore([FromForm] AddressRequest request)
    {
        if (!ValidateRequest(request, ms => request.Rules(ms, Db))) return FailedValidation();

        var d = HttpContext.Session.Get<Dictionary<string, string?>>("reg_owner");
        if (d == null)
        {
            return RedirectRoute("register.owner");
        }

        if (Actor.EmailTaken(Db, d["email"]!) || Actor.PhoneTaken(Db, d["phoneNumber"]!))
        {
            return RedirectRoute("register.owner").WithInput(d.Where(x => x.Key != "password").ToDictionary(x => x.Key, x => x.Value))
                .WithErrors(Actor.EmailTaken(Db, d["email"]!)
                    ? new Dictionary<string, string> { ["email"] = Lang.T("البريد الإلكتروني مسجّل مسبقًا.") }
                    : new Dictionary<string, string> { ["phoneNumber"] = Lang.T("رقم الجوال مسجّل مسبقًا.") });
        }

        var a = request.Validated();

        HomeOwner owner;
        using (var tx = Db.Database.BeginTransaction())
        {
            owner = new HomeOwner
            {
                FirstName = d["firstName"]!,
                LastName = d["lastName"]!,
                Email = d["email"]!,
                PhoneNumber = d["phoneNumber"]!,
                DOB = DateTime.Parse(d["DOB"]!),
                Password = d["password"]!,
                RegistrationDate = DateTime.Now,
                AccountStatus = "Active",
            };
            Db.HomeOwners.Add(owner);
            Db.SaveChanges();

            Db.Addresses.Add(new Address
            {
                Region = a["region"]!,
                City = a["city"]!,
                District = a["district"]!,
                Street = a["street"]!,
                PostalCode = a["postalCode"]!,
                HomeOwnerID = owner.HomeOwnerID,
            });
            Db.SaveChanges();
            tx.Commit();
        }

        HttpContext.Session.Forget("reg_owner", "reg_owner_address");

        Actor.LogoutAll(HttpContext);
        Actor.Login(HttpContext, "owner", owner).GetAwaiter().GetResult();

        Mailer.Send(owner.Email, "تم إنشاء حسابك", new[]
        {
            "أهلًا " + owner.FirstName + "،",
            "تم إنشاء حساب مالك منزل في دارنا بنجاح. يمكنك الآن إنشاء مشروعك الأول والبحث عن المزوّدين المعتمدين.",
            Url.RouteUrl("owner.projects.create", null, Request.Scheme)!,
        });

        return RedirectRoute("owner.welcome");
    }

    [HttpGet("/owner/welcome", Name = "owner.welcome"), Authenticate("owner"), EnsureActive]
    public IActionResult Done()
    {
        var owner = GuardUser<HomeOwner>("owner");
        return BladeView("auth.register-owner-done", new Dictionary<string, object?>
        {
            ["owner"] = owner,
            ["address"] = Db.Addresses.Where(x => x.HomeOwnerID == owner.HomeOwnerID).OrderBy(x => x.AddressID).FirstOrDefault(),
        });
    }
}
