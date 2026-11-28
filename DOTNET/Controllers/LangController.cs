using Darana.Support;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Darana.Controllers;

public class LangController : Controller
{
    [HttpGet("/lang/{locale}", Name = "lang")]
    public IActionResult Switch(string locale)
    {
        if (!Lang.Locales.Contains(locale)) return NotFound();
        Response.Cookies.Append(Lang.Cookie, locale, new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), HttpOnly = true, SameSite = SameSiteMode.Lax, Path = "/" });
        return Back();
    }
}
