using Darana.Models;
using Darana.Support;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Darana.Controllers.Owner;

[Route("owner"), Authenticate("owner"), EnsureActive]
public class RatingController : Controller
{
    private ServiceRequest Check(int id)
    {
        var r = FindOrFail(Db.ServiceRequests.Include(x => x.Project).Include(x => x.Rating)
            .Include(x => x.Offering!).ThenInclude(o => o.Provider)
            .Include(x => x.Offering!).ThenInclude(o => o.Service)
            .Include(x => x.Offering!).ThenInclude(o => o.Area)
            .FirstOrDefault(x => x.ServiceRequestID == id));
        AbortUnless(r.Project!.HomeOwnerID == GuardUser<HomeOwner>("owner").HomeOwnerID, 404);
        return r;
    }

    [HttpGet("requests/{serviceRequest:int}/rate", Name = "owner.requests.rate")]
    public IActionResult Create(int serviceRequest)
    {
        var r = Check(serviceRequest);
        if (r.ServiceStatus != "Completed" || r.Rating != null)
        {
            return RedirectRoute("owner.requests", new { request = r.ServiceRequestID })
                .WithToast(r.Rating != null ? Lang.T("قيّمت هذه الخدمة مسبقًا") : Lang.T("التقييم متاح بعد اكتمال الخدمة"), null, true);
        }

        return BladeView("owner.rate", new Dictionary<string, object?> { ["r"] = r });
    }

    [HttpPost("requests/{serviceRequest:int}/rate", Name = "owner.requests.rate.store")]
    public IActionResult Store([FromForm] RatingStoreViewModel request, int serviceRequest)
    {
        var r = Check(serviceRequest);
        AbortIf(r.ServiceStatus != "Completed" || r.Rating != null, 403);

        ModelState.Clear();
        if (!TryValidateModel(request)) return FailedValidation();

        var rating = new Rating
        {
            QualityRating = request.QualityRating!.Value,
            TimeRating = request.TimeRating!.Value,
            CostRating = request.CostRating!.Value,
            ServiceRequestID = r.ServiceRequestID,
            RatingDate = DateTime.Now,
        };
        Db.Ratings.Add(rating);
        Db.SaveChanges();

        Mailer.Send(r.Offering!.Provider!.Email, "تقييم جديد", new[]
        {
            "أهلًا " + r.Offering.Provider.FirstName + "،",
            "قيّم المالك خدمة " + r.Offering.Service!.ServiceName + ": " + rating.Average + " من 5.",
        });

        return RedirectRoute("owner.projects.show", new { project = r.ProjectID })
            .WithToast(Lang.T("شكرًا لتقييمك"), System.Net.WebUtility.HtmlEncode(r.Offering.Provider.FullName) + " · <bdi>" + rating.Average + Lang.T("</bdi> من 5"));
    }
}
