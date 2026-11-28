using Darana.Data;
using Darana.Models.Concerns;
using Darana.Support;
using Darana.Support.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Darana.Controllers;

public abstract class Controller : Microsoft.AspNetCore.Mvc.Controller
{
    protected AppDbContext Db => HttpContext.RequestServices.GetRequiredService<AppDbContext>();

    protected RedirectResponse Back()
    {
        var r = Request.Headers.Referer.ToString();
        return new RedirectResponse(r == "" ? "/" : r);
    }

    protected RedirectResponse RedirectRoute(string name, object? values = null) => new(Url.RouteUrl(name, values)!);

    protected RedirectResponse RedirectTo(string url) => new(url);

    protected RedirectResponse RedirectIntended(string fallback)
    {
        var intended = HttpContext.Session.GetString("url.intended");
        HttpContext.Session.Remove("url.intended");
        return new RedirectResponse(string.IsNullOrEmpty(intended) ? fallback : intended);
    }

    protected ViewResult BladeView(string name, IDictionary<string, object?>? data = null)
    {
        if (data != null)
        {
            foreach (var (k, v) in data) ViewData[k] = v;
        }
        return View("~/Views/" + name.Replace('.', '/') + ".cshtml");
    }

    protected static void AbortUnless(bool condition, int code = 404)
    {
        if (!condition) throw new HttpStatusException(code);
    }

    protected static void AbortIf(bool condition, int code = 404) => AbortUnless(!condition, code);

    protected static T FindOrFail<T>(T? entity) where T : class => entity ?? throw new HttpStatusException(404);

    protected T GuardUser<T>(string guard) where T : IsActor => (T)Actor.UserOf(HttpContext, Db, guard)!;

    protected RedirectResponse FailedValidation(params string[] onlyInput)
    {
        var r = Back().WithErrors(ModelState);
        if (Request.HasFormContentType) r.WithInput(Request.Form, onlyInput);
        return r;
    }

    protected bool ValidateRequest(ViewModels.DaranaRequest request, Action<Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary> rules)
    {
        if (!request.Authorize()) throw new HttpStatusException(403);
        request.PrepareForValidation();
        ModelState.Clear();
        rules(ModelState);
        return ModelState.IsValid;
    }

    protected int QueryInt(string key) => int.TryParse(Request.Query[key], out var v) ? v : 0;

    protected string? Input(string key)
    {
        if (Request.HasFormContentType && Request.Form.TryGetValue(key, out var f)) return f.ToString();
        return Request.Query.TryGetValue(key, out var q) ? q.ToString() : null;
    }
}
