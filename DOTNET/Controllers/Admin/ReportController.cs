using Darana.Models;
using Darana.Support;
using Darana.Support.Middleware;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Darana.Controllers.Admin;

[Route("admin"), Authenticate("admin"), EnsureActive]
public class ReportController : Controller
{
    public static readonly Dictionary<string, string> TYPES = new() { ["financial"] = "التقرير المالي", ["demand"] = "الطلب مقابل العرض" };

    public static readonly Dictionary<string, (string Label, double Min)> LEVELS = new()
    {
        ["high"] = ("مرتفع", 3.0), ["medium"] = ("متوسط", 1.0), ["low"] = ("منخفض", 0.0),
    };

    public const int MONTHS = 6;

    private readonly IConfiguration _config;

    public ReportController(IConfiguration config) => _config = config;

    private string Type() => Input("type") is { } t && TYPES.ContainsKey(t) ? t : "financial";

    [HttpGet("reports", Name = "admin.reports")]
    public IActionResult Index([FromQuery] ReportFilterViewModel request)
    {
        var type = Type();
        if (type == "demand")
        {
            return BladeView("admin.reports", new Dictionary<string, object?> { ["type"] = type, ["rows"] = DemandRows(Db), ["since"] = DateTime.Today.AddMonths(-MONTHS) });
        }

        request.Merge();
        ModelState.Clear();
        request.Rules(ModelState);
        if (!ModelState.IsValid) return FailedValidation();

        return BladeView("admin.reports", new Dictionary<string, object?>
        {
            ["type"] = type, ["from"] = request.From, ["to"] = request.To, ["rows"] = FinancialRows(Db, request.From!, request.To!, _config.GetValue<double>("Darana:VatRate")),
        });
    }

    [HttpGet("reports/export", Name = "admin.reports.export")]
    public IActionResult Export([FromQuery] ReportFilterViewModel request)
    {
        byte[] bytes;
        string name;
        if (Type() == "demand")
        {
            var rows = DemandRows(Db).Select(r => new object?[] { r["service"], r["city"], r["requests"], r["providers"], Math.Round((double)r["ratio"]!, 2), Lang.T(LEVELS[(string)r["level"]!].Label) }).ToList();
            bytes = Xlsx.Build(Lang.T("الطلب مقابل العرض"), new[] { Lang.T("الخدمة"), Lang.T("المدينة"), Lang.T("عدد الطلبات"), Lang.T("عدد المزوّدين"), Lang.T("الطلبات لكل مزوّد"), Lang.T("المستوى") }, rows);
            name = "darana-demand-" + DateTime.Today.ToString("yyyy-MM-dd") + ".xlsx";
        }
        else
        {
            request.Merge();
            ModelState.Clear();
            request.Rules(ModelState);
            if (!ModelState.IsValid) return FailedValidation();
            var rows = FinancialRows(Db, request.From!, request.To!, _config.GetValue<double>("Darana:VatRate"))
                .Select(r => new object?[] { r["date"], r["provider"], r["plan"], r["method"], Math.Round((double)r["amount"]!, 2), Math.Round((double)r["vat"]!, 2), r["status"] }).ToList();
            bytes = Xlsx.Build(Lang.T("التقرير المالي"), new[] { Lang.T("التاريخ"), Lang.T("اسم المزوّد"), Lang.T("الباقة"), Lang.T("طريقة الدفع"), Lang.T("المبلغ (ر.س)"), Lang.T("الضريبة (ر.س)"), Lang.T("حالة العملية") }, rows);
            name = "darana-financial-" + request.From + "-" + request.To + ".xlsx";
        }

        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", name);
    }

    public static List<Dictionary<string, object?>> FinancialRows(Darana.Data.AppDbContext db, string from, string to, double rate)
    {
        var f = DateTime.Parse(from);
        var t = DateTime.Parse(to).AddDays(1).AddTicks(-10_000_000);
        return db.Payments.Include(p => p.Subscription!).ThenInclude(s => s.Plan).Include(p => p.Subscription!).ThenInclude(s => s.Provider)
            .Where(p => p.PaymentDate >= f && p.PaymentDate <= t).OrderBy(p => p.PaymentDate).ToList()
            .Select(p => new Dictionary<string, object?>
            {
                ["payment"] = p,
                ["date"] = p.PaymentDate.ToString("yyyy-MM-dd"),
                ["provider"] = p.Subscription!.Provider!.FullName,
                ["plan"] = Lang.T(p.Subscription.Plan!.PlanName),
                ["method"] = Payment.METHODS.TryGetValue(p.PaymentMethod, out var m) ? Lang.T(m) : p.PaymentMethod,
                ["amount"] = (double)p.Amount,
                ["vat"] = Math.Round((double)p.Amount - (double)p.Amount / (1 + rate), 2, MidpointRounding.AwayFromZero),
                ["status"] = Status.Payment(p.PaymentStatus).Label,
            }).ToList();
    }

    public static List<Dictionary<string, object?>> DemandRows(Darana.Data.AppDbContext db)
    {
        var since = DateTime.Today.AddMonths(-MONTHS);
        var requests = db.ServiceRequests.Include(r => r.Offering!).ThenInclude(o => o.Service).Include(r => r.Offering!).ThenInclude(o => o.Area)
            .Where(r => r.RequestDate >= since).ToList()
            .GroupBy(r => r.Offering!.ServiceID + "|" + r.Offering.ServiceAreaID).ToDictionary(g => g.Key, g => g.ToList());
        var offerings = db.ServiceOfferings.Include(o => o.Service).Include(o => o.Area).Where(o => o.IsActive).ToList()
            .GroupBy(o => o.ServiceID + "|" + o.ServiceAreaID).ToDictionary(g => g.Key, g => g.ToList());

        var rows = new List<Dictionary<string, object?>>();
        foreach (var key in requests.Keys.Concat(offerings.Keys).Distinct())
        {
            var sample = offerings.TryGetValue(key, out var offs) ? offs[0] : requests[key][0].Offering!;
            var n = requests.TryGetValue(key, out var reqs) ? reqs.Count : 0;
            var p = offs?.Select(o => o.ServiceProviderID).Distinct().Count() ?? 0;
            var ratio = p > 0 ? (double)n / p : n;
            var level = ratio >= LEVELS["high"].Min || (p == 0 && n > 0) ? "high" : (ratio >= LEVELS["medium"].Min ? "medium" : "low");
            rows.Add(new Dictionary<string, object?>
            {
                ["service"] = Lang.T(sample.Service!.ServiceName), ["city"] = Lang.T(sample.Area!.City), ["requests"] = n, ["providers"] = p, ["ratio"] = ratio, ["level"] = level,
            });
        }

        return rows.OrderByDescending(r => (double)r["ratio"]!).ThenByDescending(r => (int)r["requests"]!).ToList();
    }
}
