using Darana.Support;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.Support.Services;
using Microsoft.AspNetCore.Mvc;

namespace Darana.Controllers;

public class NotificationController : Controller
{
    [HttpGet("/notifications", Name = "notifications"), EnsureActive]
    public IActionResult Index()
    {
        var guard = Actor.Guard(HttpContext);
        if (guard == null)
        {
            return RedirectRoute("login");
        }

        var seenAt = HttpContext.Session.Get<string>("notifications_seen_at");
        var seen = seenAt != null ? DateTime.Parse(seenAt) : DateTime.Now.AddDays(-7);
        var items = NotificationFeed.For(Db, Url, guard, Actor.User(HttpContext, Db)).Select(i => new Dictionary<string, object?>
        {
            ["icon"] = i.Icon, ["tone"] = i.Tone, ["title"] = i.Title, ["sub"] = i.Sub, ["at"] = i.At, ["url"] = i.Url,
            ["new"] = i.At != null && i.At > seen,
            ["attention"] = i.Tone == "warn" || i.Tone == "err",
            ["group"] = Group(i.At),
        }).ToList();
        HttpContext.Session.Put("notifications_seen_at", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

        var names = new Dictionary<string, string>
        {
            ["today"] = Lang.T("اليوم"), ["yesterday"] = Lang.T("أمس"), ["week"] = Lang.T("هذا الأسبوع"), ["older"] = Lang.T("أقدم"), ["general"] = Lang.T("تنبيهات عامة"),
        };
        var groups = names.Keys.Select(g => new { g, list = items.Where(i => (string)i["group"]! == g).ToList() })
            .Where(x => x.list.Count > 0)
            .Select(x => new Dictionary<string, object?> { ["name"] = names[x.g], ["items"] = x.list }).ToList();

        return BladeView("notifications", new Dictionary<string, object?>
        {
            ["items"] = items,
            ["groups"] = groups,
            ["newCount"] = items.Count(i => (bool)i["new"]!),
            ["attention"] = items.Count(i => (bool)i["attention"]!),
        });
    }

    private static string Group(DateTime? at)
    {
        if (at == null) return "general";
        var d = at.Value.Date;
        var today = DateTime.Today;
        if (d >= today) return "today";
        if (d == today.AddDays(-1)) return "yesterday";
        return d >= today.AddDays(-7) ? "week" : "older";
    }
}
