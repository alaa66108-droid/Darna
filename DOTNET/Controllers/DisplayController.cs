using Darana.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Darana.Controllers;

public class DisplayController : Controller
{
    [HttpGet("/display", Name = "display")]
    public IActionResult Edit()
    {
        if (Ui.CookieName(HttpContext) == null) return RedirectRoute("login");
        return BladeView("display", new Dictionary<string, object?> { ["ui"] = Ui.Current(HttpContext) });
    }

    [HttpPost("/display", Name = "display.update")]
    public IActionResult Update()
    {
        var name = Ui.CookieName(HttpContext);
        if (name == null) return RedirectRoute("login");
        var reset = Request.Form.ContainsKey("reset");
        var values = reset
            ? new Dictionary<string, string?>()
            : Ui.OPTIONS.Keys.Where(k => Request.Form.ContainsKey(k)).ToDictionary(k => k, k => (string?)Request.Form[k].ToString());
        Response.Cookies.Append(name, Ui.CookieValue(values), new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), HttpOnly = false, SameSite = SameSiteMode.Lax, Path = "/" });
        return RedirectRoute("display").WithToast(reset ? Lang.T("تمت استعادة الإعدادات الافتراضية") : Lang.T("تم حفظ إعدادات العرض"));
    }
}
