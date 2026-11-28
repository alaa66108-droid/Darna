using Darana.Models;
using Darana.Models.Concerns;
using Darana.Support;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.Support.Services;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace Darana.Controllers.Auth;

public class LoginController : Controller
{
    private readonly RateLimiter _limiter;
    private readonly IConfiguration _config;
    private readonly IMemoryCache _cache;

    public LoginController(RateLimiter limiter, IConfiguration config, IMemoryCache cache)
    {
        _limiter = limiter;
        _config = config;
        _cache = cache;
    }

    [HttpGet("/login", Name = "login"), RedirectIfAuthenticated]
    public IActionResult Show()
    {
        string? pendingUrl = null;
        var id = TempData.Peek("pending_id");
        if (id != null)
        {
            pendingUrl = SignedUrl.SignedRoute(Url, "register.provider.status", new { provider = id });
        }
        return BladeView("auth.login", new Dictionary<string, object?> { ["pendingUrl"] = pendingUrl });
    }

    [HttpPost("/login", Name = "login.store"), RedirectIfAuthenticated]
    public IActionResult Store([FromForm] LoginViewModel request)
    {
        request.Merge();
        ModelState.Clear();
        if (!TryValidateModel(request)) return FailedValidation("email");

        var email = request.Email!;
        var key = "login:" + Sha1(email);
        var max = _config.GetValue<int>("Darana:LoginAttempts");
        if (_limiter.TooManyAttempts(key, max))
        {
            var m = (int)Math.Ceiling(_limiter.AvailableIn(key) / 60.0);
            return Back().WithInput(Request.Form, "email").With("login_error", "lockout").With("lockout_minutes", Math.Max(1, m));
        }

        var (guard, user) = Find(email);
        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.Password))
        {
            _limiter.Hit(key, _config.GetValue<int>("Darana:LoginDecayMinutes") * 60);
            return Back().WithInput(Request.Form, "email").With("login_error", "invalid")
                .WithErrors(new Dictionary<string, string> { ["password"] = Lang.T("كلمة المرور غير صحيحة.") });
        }

        _limiter.Clear(key);

        if (user.IsSuspended())
        {
            return Back().WithInput(Request.Form, "email").With("login_error", "suspended");
        }

        if (guard == "provider" && !((ServiceProvider)user).IsApproved())
        {
            var p = (ServiceProvider)user;
            return Back().WithInput(Request.Form, "email")
                .With("login_error", p.ApprovalStatus == "Rejected" ? "rejected" : "pending")
                .With("pending_id", p.ServiceProviderID);
        }

        Actor.LogoutAll(HttpContext);
        Actor.Login(HttpContext, guard!, user).GetAwaiter().GetResult();
        HttpContext.Session.Forget("notifications_seen_at");

        Housekeeping.RunOncePerDay(Db, _config, _cache);

        var home = Actor.Home(Url, HttpContext, guard);
        if (guard == "owner" && !Db.Projects.Any(x => x.HomeOwnerID == ((HomeOwner)user).HomeOwnerID && x.ProjectStatus != "Deleted"))
        {
            home = Url.RouteUrl("owner.projects")!;
        }

        return RedirectIntended(home);
    }

    [HttpPost("/logout", Name = "logout")]
    public IActionResult Destroy()
    {
        var first = Actor.User(HttpContext, Db)?.FirstName;
        Actor.LogoutAll(HttpContext);
        HttpContext.Session.Clear();
        return RedirectRoute("login").WithToast(Lang.T("تم تسجيل الخروج بنجاح"), first != null ? Lang.T("نراك قريبًا يا ") + System.Net.WebUtility.HtmlEncode(first) : Lang.T("نراك قريبًا"));
    }

    private (string? Guard, IsActor? User) Find(string email)
    {
        IsActor? u = Db.Admins.FirstOrDefault(a => a.Email.ToLower() == email);
        if (u != null) return ("admin", u);
        u = Db.ServiceProviders.FirstOrDefault(a => a.Email.ToLower() == email);
        if (u != null) return ("provider", u);
        u = Db.HomeOwners.FirstOrDefault(a => a.Email.ToLower() == email);
        if (u != null) return ("owner", u);
        return (null, null);
    }

    private static string Sha1(string s) =>
        Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(System.Text.Encoding.UTF8.GetBytes(s))).ToLowerInvariant();
}
