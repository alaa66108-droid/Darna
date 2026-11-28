using Darana.Models;
using Darana.Support;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Darana.Controllers.Owner;

[Route("owner"), Authenticate("owner"), EnsureActive]
public class ProjectWizardController : Controller
{
    private readonly ILogger<ProjectWizardController> _log;

    public ProjectWizardController(ILogger<ProjectWizardController> log) => _log = log;

    private HomeOwner OwnerUser() => GuardUser<HomeOwner>("owner");

    private Dictionary<string, string?> Draft() => HttpContext.Session.Get<Dictionary<string, string?>>("project_draft") ?? new();

    private Address? OwnedAddress(int? id)
    {
        if (id is null or 0) return null;
        var ownerID = OwnerUser().HomeOwnerID;
        return Db.Addresses.FirstOrDefault(a => a.HomeOwnerID == ownerID && a.AddressID == id);
    }

    private static int? DraftInt(Dictionary<string, string?> d, string key) => d.TryGetValue(key, out var v) && int.TryParse(v, out var i) ? i : null;

    private IActionResult WizardView(int step, Dictionary<string, object?>? extra = null)
    {
        var d = Draft();
        var data = new Dictionary<string, object?>(extra ?? new());
        data.TryAdd("step", step);
        data.TryAdd("d", d);
        data.TryAdd("owner", OwnerUser());
        data.TryAdd("addr", OwnedAddress(DraftInt(d, "addressID")));
        return BladeView("owner.wizard", data);
    }

    [HttpGet("projects/create", Name = "owner.projects.create")]
    public IActionResult Details()
    {
        return WizardView(1);
    }

    [HttpPost("projects/create", Name = "owner.projects.create.details")]
    public IActionResult DetailsStore([FromForm] ProjectDetailsRequest request)
    {
        if (!ValidateRequest(request, ms => request.Rules(ms, Db, OwnerUser()))) return FailedValidation();

        var d = Draft();
        d["projectName"] = request.ProjectName;
        d["startDate"] = request.StartDate;
        HttpContext.Session.Put("project_draft", d);

        return RedirectRoute("owner.projects.create.address");
    }

    [HttpGet("projects/create/address", Name = "owner.projects.create.address")]
    public IActionResult Address()
    {
        if (string.IsNullOrEmpty(Draft().GetValueOrDefault("projectName")))
        {
            return RedirectRoute("owner.projects.create");
        }

        var ownerID = OwnerUser().HomeOwnerID;
        var addresses = Db.Addresses.Where(a => a.HomeOwnerID == ownerID).ToList();
        var newFlag = Input("new") is "1" or "true" or "on" or "yes"
            || addresses.Count == 0
            || OldInput.HasOldInput(TempData, "district");

        return WizardView(2, new Dictionary<string, object?> { ["addresses"] = addresses, ["new"] = newFlag, ["regions"] = ServiceArea.Regions(Db) });
    }

    [HttpPost("projects/create/address", Name = "owner.projects.create.address.store")]
    public IActionResult AddressStore([FromForm] AddressPickViewModel request)
    {
        ModelState.Clear();
        if (request.AddressID == null || OwnedAddress(request.AddressID) == null)
        {
            ModelState.AddModelError("addressID", Lang.T("اختر عنوان المشروع أو أضف عنوانًا جديدًا."));
            return FailedValidation();
        }

        var d = Draft();
        d["addressID"] = request.AddressID.Value.ToString();
        HttpContext.Session.Put("project_draft", d);

        return RedirectRoute("owner.projects.create.review");
    }

    [HttpPost("projects/create/address/new", Name = "owner.projects.create.address.new")]
    public IActionResult AddressNew([FromForm] AddressRequest request)
    {
        if (!ValidateRequest(request, ms => request.Rules(ms, Db))) return FailedValidation();

        var v = request.Validated();
        var a = new Address
        {
            Region = v["region"], City = v["city"], District = v["district"], Street = v["street"], PostalCode = v["postalCode"],
            HomeOwnerID = OwnerUser().HomeOwnerID,
        };
        Db.Addresses.Add(a);
        Db.SaveChanges();

        var d = Draft();
        d["addressID"] = a.AddressID.ToString();
        HttpContext.Session.Put("project_draft", d);

        return RedirectRoute("owner.projects.create.address").WithToast(Lang.T("تم حفظ العنوان"), System.Net.WebUtility.HtmlEncode(a.Line1));
    }

    [HttpGet("projects/create/review", Name = "owner.projects.create.review")]
    public IActionResult Review()
    {
        var d = Draft();
        if (string.IsNullOrEmpty(d.GetValueOrDefault("projectName")))
        {
            return RedirectRoute("owner.projects.create");
        }

        if (OwnedAddress(DraftInt(d, "addressID")) == null)
        {
            return RedirectRoute("owner.projects.create.address");
        }

        return WizardView(3);
    }

    [HttpPost("projects/create/review", Name = "owner.projects.store")]
    public IActionResult Store()
    {
        var d = Draft();
        var addr = OwnedAddress(DraftInt(d, "addressID"));
        if (string.IsNullOrEmpty(d.GetValueOrDefault("projectName")) || addr == null)
        {
            return RedirectRoute("owner.projects.create");
        }

        var v = new ProjectDetailsRequest { ProjectName = d.GetValueOrDefault("projectName"), StartDate = d.GetValueOrDefault("startDate") };
        ModelState.Clear();
        v.Rules(ModelState, Db, OwnerUser());
        if (!ModelState.IsValid)
        {
            return RedirectRoute("owner.projects.create").WithErrors(ModelState).WithInput(d);
        }

        Project project;
        try
        {
            using var tx = Db.Database.BeginTransaction();
            Simulate.MaybeFail();
            project = new Project
            {
                HomeOwnerID = OwnerUser().HomeOwnerID,
                AddressID = addr.AddressID,
                ProjectName = d["projectName"]!,
                StartDate = DateTime.Parse(d["startDate"]!),
                ProjectStatus = "Active",
            };
            Db.Projects.Add(project);
            Db.SaveChanges();
            tx.Commit();
        }
        catch (Exception e)
        {
            _log.LogError("Project save failed: " + e.Message);
            return RedirectRoute("owner.projects.create.review").With("save_failed", true);
        }

        HttpContext.Session.Forget("project_draft");

        return RedirectRoute("owner.projects.created", new { project = project.ProjectID });
    }

    [HttpGet("projects/create/cancel", Name = "owner.projects.create.cancel")]
    public IActionResult Cancel()
    {
        HttpContext.Session.Forget("project_draft");
        return RedirectRoute("owner.projects");
    }
}
