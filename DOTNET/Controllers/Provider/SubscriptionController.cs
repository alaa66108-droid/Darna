using Darana.Models;
using Darana.Support.Middleware;
using Darana.Support.Services;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Darana.Controllers.Provider;

[Route("provider"), Authenticate("provider"), EnsureActive, EnsureApproved]
public class SubscriptionController : Controller
{
    private ServiceProvider ProviderUser() => GuardUser<ServiceProvider>("provider");

    [HttpGet("subscription", Name = "provider.subscription")]
    public IActionResult Index()
    {
        return RedirectTo(Url.RouteUrl("provider.profile") + "#subscription");
    }

    public static Dictionary<string, object?> SectionData(Darana.Data.AppDbContext db, int providerID)
    {
        var subs = db.Subscriptions.Include(s => s.Plan).Include(s => s.Payment).Where(s => s.ServiceProviderID == providerID)
            .OrderByDescending(s => s.StartDate).ThenByDescending(s => s.SubscriptionID).ToList();

        return new Dictionary<string, object?>
        {
            ["current"] = subs.FirstOrDefault(s => s.SubscriptionStatus == "Active"),
            ["queued"] = subs.Where(s => s.SubscriptionStatus == "Pending" && s.Payment?.PaymentStatus == "Paid").ToList(),
            ["history"] = subs,
            ["plans"] = Plans.Cards(db),
        };
    }

    [HttpGet("subscription/pay/{plan:int}", Name = "provider.subscription.pay")]
    public IActionResult Pay(int plan)
    {
        var pl = FindOrFail(Db.SubscriptionPlans.Find(plan));
        AbortUnless(pl.IsActive, 404);
        return BladeView("provider.pay", new Dictionary<string, object?>
        {
            ["plan"] = pl, ["start"] = SubscriptionService.NextStart(Db, ProviderUser().ServiceProviderID), ["retryOf"] = null,
        });
    }

    [HttpPost("subscription/pay/{plan:int}", Name = "provider.subscription.charge")]
    public IActionResult Charge([FromForm] PaymentViewModel request, int plan, [FromServices] SubscriptionService svc)
    {
        var pl = FindOrFail(Db.SubscriptionPlans.Find(plan));
        AbortUnless(pl.IsActive, 404);
        var card = ValidatePayment(request);
        if (card == null) return FailedValidation();

        var pay = svc.Subscribe(Url, ProviderUser(), pl, request.PaymentMethod!, card);

        return RedirectRoute("provider.subscription.result", new { payment = pay.PaymentID });
    }

    [HttpGet("subscription/result/{payment:int}", Name = "provider.subscription.result")]
    public IActionResult Result(int payment)
    {
        var pay = Mine(payment);
        return BladeView("provider.pay-result", new Dictionary<string, object?> { ["pay"] = pay });
    }

    [HttpGet("subscription/retry/{payment:int}", Name = "provider.subscription.retry")]
    public IActionResult Retry(int payment)
    {
        var pay = Mine(payment);
        AbortUnless(pay.PaymentStatus == "Failed", 404);
        var plan = pay.Subscription!.Plan;

        return BladeView("provider.pay", new Dictionary<string, object?>
        {
            ["plan"] = plan, ["start"] = SubscriptionService.NextStart(Db, ProviderUser().ServiceProviderID), ["retryOf"] = pay,
        });
    }

    [HttpPost("subscription/retry/{payment:int}", Name = "provider.subscription.retry.charge")]
    public IActionResult RetryCharge([FromForm] PaymentViewModel request, int payment, [FromServices] SubscriptionService svc)
    {
        var old = Mine(payment);
        AbortUnless(old.PaymentStatus == "Failed", 404);
        var card = ValidatePayment(request);
        if (card == null) return FailedValidation();

        var pay = svc.Retry(Url, ProviderUser(), old, request.PaymentMethod!, card);

        return RedirectRoute("provider.subscription.result", new { payment = pay.PaymentID });
    }

    [HttpGet("invoices/{payment:int}", Name = "provider.invoice")]
    public IActionResult Invoice(int payment)
    {
        var pay = Mine(payment);
        AbortUnless(pay.PaymentStatus == "Paid", 404);

        return BladeView("provider.invoice", new Dictionary<string, object?> { ["pay"] = pay, ["p"] = ProviderUser() });
    }

    private Payment Mine(int id)
    {
        var payment = FindOrFail(Db.Payments.Include(x => x.Subscription!).ThenInclude(s => s.Plan).FirstOrDefault(x => x.PaymentID == id));
        AbortUnless(payment.Subscription != null && payment.Subscription.ServiceProviderID == ProviderUser().ServiceProviderID, 404);
        return payment;
    }

    private Dictionary<string, string>? ValidatePayment(PaymentViewModel request)
    {
        var apple = request.PaymentMethod == "Apple Pay";
        ModelState.Clear();
        request.Rules(ModelState);
        if (!ModelState.IsValid) return null;

        return apple ? new Dictionary<string, string>() : new Dictionary<string, string>
        {
            ["number"] = request.CardNumber!, ["expiry"] = request.CardExpiry!, ["cvv"] = request.CardCvv!, ["name"] = request.CardName!,
        };
    }
}
