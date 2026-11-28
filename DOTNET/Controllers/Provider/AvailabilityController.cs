using Darana.Models;
using Darana.Support;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.Support.Services;
using Microsoft.AspNetCore.Mvc;

namespace Darana.Controllers.Provider;

[Route("provider"), Authenticate("provider"), EnsureActive, EnsureApproved]
public class AvailabilityController : Controller
{
    private ServiceProvider ProviderUser() => GuardUser<ServiceProvider>("provider");

    [HttpGet("availability", Name = "provider.availability")]
    public IActionResult Show()
    {
        var pid = ProviderUser().ServiceProviderID;
        var rows = Db.ProviderAvailabilities.Where(x => x.ServiceProviderID == pid).OrderBy(x => x.DayOfWeek).ThenBy(x => x.StartTime).ToList();
        return BladeView("provider.availability", new Dictionary<string, object?> { ["rows"] = rows, ["times"] = Times() });
    }

    [HttpPut("availability", Name = "provider.availability.update")]
    public IActionResult Update()
    {
        var p = ProviderUser();
        var times = Times().Keys.ToList();
        var form = Request.Form;
        var keys = form.Keys.Select(k => System.Text.RegularExpressions.Regex.Match(k, @"^rows\[([^\]]+)\]\[day\]$")).Where(m => m.Success).Select(m => m.Groups[1].Value).ToList();
        var clean = new List<(int Day, string From, string To)>();
        foreach (var k in keys)
        {
            var dayOk = int.TryParse(form["rows[" + k + "][day]"], out var day);
            var from = form["rows[" + k + "][from]"].ToString();
            var to = form["rows[" + k + "][to]"].ToString();
            if (!dayOk || day < 0 || day > 6 || !times.Contains(from) || !times.Contains(to))
            {
                throw ValidationException.WithMessages(new() { ["rows"] = Lang.T("اختر اليوم وبداية الوقت ونهايته لكل فترة.") });
            }
            if (AvailabilityService.Minutes(to) - AvailabilityService.Minutes(from) < ProviderAvailability.SLOT_MINUTES)
            {
                throw ValidationException.WithMessages(new() { ["rows"] = Lang.T("كل فترة ساعة واحدة على الأقل، ونهايتها بعد بدايتها.") });
            }
            clean.Add((day, from, to));
        }
        foreach (var g in clean.GroupBy(r => r.Day))
        {
            var sorted = g.OrderBy(r => AvailabilityService.Minutes(r.From)).ToList();
            for (var i = 1; i < sorted.Count; i++)
            {
                if (AvailabilityService.Minutes(sorted[i].From) < AvailabilityService.Minutes(sorted[i - 1].To))
                {
                    throw ValidationException.WithMessages(new() { ["rows"] = Lang.T("فترات يوم ") + Lang.T(ProviderAvailability.DAYS[g.Key]) + Lang.T(" متداخلة. عدّلها ثم احفظ.") });
                }
            }
        }

        using (var tx = Db.Database.BeginTransaction())
        {
            Db.ProviderAvailabilities.RemoveRange(Db.ProviderAvailabilities.Where(x => x.ServiceProviderID == p.ServiceProviderID));
            foreach (var r in clean)
            {
                Db.ProviderAvailabilities.Add(new ProviderAvailability
                {
                    ServiceProviderID = p.ServiceProviderID, DayOfWeek = (byte)r.Day, StartTime = TimeSpan.Parse(r.From + ":00"), EndTime = TimeSpan.Parse(r.To + ":00"),
                });
            }
            Db.SaveChanges();
            tx.Commit();
        }

        return RedirectRoute("provider.availability").WithToast(Lang.T("تم حفظ أوقاتك المتاحة"), Lang.T("تظهر الآن في تقويم حجز المعاينة لدى الملّاك"));
    }

    public static Dictionary<string, string> Times()
    {
        var output = new Dictionary<string, string>();
        for (var m = 8 * 60; m <= 22 * 60; m += 30)
        {
            var hm = AvailabilityService.Hm(m);
            output[hm] = DaDate.Time(hm);
        }
        return output;
    }
}
