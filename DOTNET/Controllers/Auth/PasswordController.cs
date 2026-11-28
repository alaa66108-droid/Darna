using Darana.Models.Concerns;
using Darana.Support;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Darana.Controllers.Auth;

public class PasswordController : Controller
{
    private static readonly string[] MODELS = { "admin", "provider", "owner" };

    [HttpGet("/password/forgot", Name = "password.forgot"), RedirectIfAuthenticated]
    public IActionResult Forgot()
    {
        return BladeView("auth.password-forgot");
    }

    [HttpPost("/password/forgot", Name = "password.send"), RedirectIfAuthenticated]
    public IActionResult Send([FromForm] ForgotPasswordViewModel request)
    {
        request.Merge();
        ModelState.Clear();
        if (!TryValidateModel(request)) return FailedValidation();

        foreach (var type in MODELS)
        {
            var u = Query(type, request.Email!);
            if (u != null && !u.IsSuspended())
            {
                var url = SignedUrl.TemporarySignedRoute(Url, "password.reset", DateTime.UtcNow.AddMinutes(30), new { type, id = u.GetKey(), h = Sha1(u.Password) });
                Mailer.Send(u.Email, "إعادة تعيين كلمة المرور", new[] { "أهلًا " + u.FirstName + "،", "استخدم الرابط التالي لتعيين كلمة مرور جديدة خلال 30 دقيقة:", url, "إذا لم تطلب ذلك فتجاهل هذه الرسالة." });
                break;
            }
        }

        return Back().With("sent", true).WithInput(Request.Form);
    }

    [HttpGet("/password/reset/{type}/{id:int}", Name = "password.reset"), RedirectIfAuthenticated, ValidateSignature]
    public IActionResult Reset(string type, int id)
    {
        var u = Resolve(type, id);
        if (u == null)
        {
            return RedirectRoute("password.forgot").With("link_invalid", true);
        }

        return BladeView("auth.password-reset", new Dictionary<string, object?>
        {
            ["action"] = Request.Scheme + "://" + Request.Host + Request.Path + Request.QueryString,
            ["email"] = u.Email,
        });
    }

    [HttpPost("/password/reset/{type}/{id:int}", Name = "password.update"), RedirectIfAuthenticated, ValidateSignature]
    public IActionResult Update(string type, int id, [FromForm] ResetPasswordViewModel request)
    {
        var u = Resolve(type, id);
        if (u == null)
        {
            return RedirectRoute("password.forgot").With("link_invalid", true);
        }

        ModelState.Clear();
        DaranaRequest.PasswordRules(ModelState, request.Password, u.PhoneNumber, u.Email);
        DaranaRequest.ConfirmRules(ModelState, request.Password, request.PasswordConfirmation);
        if (!ModelState.IsValid) return FailedValidation();

        u.Password = BCrypt.Net.BCrypt.HashPassword(request.Password);
        Db.SaveChanges();

        return RedirectRoute("login").WithToast(Lang.T("تم تعيين كلمة المرور الجديدة"), Lang.T("سجّل دخولك بكلمة المرور الجديدة"));
    }

    private IsActor? Resolve(string type, int id)
    {
        IsActor? u = type switch
        {
            "admin" => Db.Admins.Find(id),
            "provider" => Db.ServiceProviders.Find(id),
            "owner" => Db.HomeOwners.Find(id),
            _ => null,
        };
        return (u != null && System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
            System.Text.Encoding.UTF8.GetBytes(Sha1(u.Password)), System.Text.Encoding.UTF8.GetBytes(Request.Query["h"].ToString()))) ? u : null;
    }

    private IsActor? Query(string type, string email) => type switch
    {
        "admin" => Db.Admins.FirstOrDefault(x => x.Email.ToLower() == email),
        "provider" => Db.ServiceProviders.FirstOrDefault(x => x.Email.ToLower() == email),
        _ => Db.HomeOwners.FirstOrDefault(x => x.Email.ToLower() == email),
    };

    private static string Sha1(string s) =>
        Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(System.Text.Encoding.UTF8.GetBytes(s))).ToLowerInvariant();
}
