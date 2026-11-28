using Darana.Models;
using Darana.Support;
using Darana.Support.Http;
using Darana.Support.Middleware;
using Darana.Support.Services;
using Darana.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Darana.Controllers.Owner;

[Route("owner"), Authenticate("owner"), EnsureActive]
public class ProjectController : Controller
{
    private HomeOwner OwnerUser() => GuardUser<HomeOwner>("owner");

    private Project Mine(Project p, bool notDeleted = true)
    {
        AbortUnless(p.HomeOwnerID == OwnerUser().HomeOwnerID && (!notDeleted || !p.IsDeleted()), 404);
        return p;
    }

    [HttpGet("projects", Name = "owner.projects")]
    public IActionResult Index()
    {
        var status = Input("status") == "completed" ? "Completed" : "Active";
        var ownerID = OwnerUser().HomeOwnerID;
        var all = Db.Projects.Include(x => x.Address).Include(x => x.Requests).ThenInclude(r => r.Offering)
            .Where(x => x.HomeOwnerID == ownerID && x.ProjectStatus != "Deleted").OrderByDescending(x => x.ProjectID).ToList();
        var projects = all.Where(x => x.ProjectStatus == status).ToList();

        int? @new = QueryInt("new") is var n && n != 0 ? n : null;
        Toast? toast = null;
        var p = @new != null ? all.FirstOrDefault(x => x.ProjectID == @new) : null;
        if (@new != null && p != null)
        {
            toast = new Toast(Lang.T("تم إنشاء مشروع «") + p.ProjectName + "»", Lang.T("رقم المرجع <bdi>") + System.Net.WebUtility.HtmlEncode(p.Ref) + "</bdi>");
        }

        return BladeView("owner.projects", new Dictionary<string, object?>
        {
            ["projects"] = projects, ["all"] = all, ["status"] = status, ["new"] = @new, ["toastNow"] = toast,
            ["counts"] = new Dictionary<string, int> { ["Active"] = all.Count(x => x.ProjectStatus == "Active"), ["Completed"] = all.Count(x => x.ProjectStatus == "Completed") },
        });
    }

    [HttpGet("projects/{project:int}/created", Name = "owner.projects.created")]
    public IActionResult Created(int project)
    {
        var p = Mine(FindOrFail(Db.Projects.Include(x => x.Address).FirstOrDefault(x => x.ProjectID == project)));
        return BladeView("owner.project-created", new Dictionary<string, object?> { ["p"] = p, ["owner"] = OwnerUser() });
    }

    [HttpGet("projects/{project:int}", Name = "owner.projects.show")]
    public IActionResult Show(int project)
    {
        var p = Mine(FindOrFail(Db.Projects.Find(project)));
        p = Db.Projects
            .Include(x => x.Address)
            .Include(x => x.Requests).ThenInclude(r => r.Offering!).ThenInclude(o => o.Service)
            .Include(x => x.Requests).ThenInclude(r => r.Offering!).ThenInclude(o => o.Provider)
            .Include(x => x.Requests).ThenInclude(r => r.Offering!).ThenInclude(o => o.Area)
            .Include(x => x.Requests).ThenInclude(r => r.Rating)
            .Include(x => x.Appointments).ThenInclude(a => a.Offering!).ThenInclude(o => o.Service)
            .Include(x => x.Appointments).ThenInclude(a => a.Offering!).ThenInclude(o => o.Provider)
            .First(x => x.ProjectID == p.ProjectID);

        return BladeView("owner.project-show", new Dictionary<string, object?> { ["p"] = p, ["canComplete"] = ProjectService.CanComplete(p) });
    }

    [HttpGet("projects/{project:int}/edit", Name = "owner.projects.edit")]
    public IActionResult Edit(int project)
    {
        var p = Mine(FindOrFail(Db.Projects.Find(project)));
        AbortUnless(p.IsActive(), 404);
        var ownerID = OwnerUser().HomeOwnerID;
        return BladeView("owner.project-edit", new Dictionary<string, object?> { ["p"] = p, ["addresses"] = Db.Addresses.Where(a => a.HomeOwnerID == ownerID).ToList() });
    }

    [HttpPut("projects/{project:int}", Name = "owner.projects.update")]
    public IActionResult Update([FromForm] ProjectDetailsRequest request, [FromForm] AddressPickViewModel pick, int project)
    {
        var p = FindOrFail(Db.Projects.Include(x => x.Address).FirstOrDefault(x => x.ProjectID == project));
        if (!ValidateRequest(request, ms => request.Rules(ms, Db, OwnerUser(), p))) return FailedValidation();

        Mine(p);
        AbortUnless(p.IsActive(), 404);

        var ownerID = OwnerUser().HomeOwnerID;
        if (pick.AddressID == null || !Db.Addresses.Any(a => a.HomeOwnerID == ownerID && a.AddressID == pick.AddressID))
        {
            ModelState.AddModelError("addressID", Lang.T("اختر عنوان المشروع أو أضف عنوانًا جديدًا."));
            return FailedValidation();
        }

        var newAddr = pick.AddressID.Value;
        if (newAddr != p.AddressID && Db.ServiceRequests.Any(r => r.ProjectID == p.ProjectID && new[] { "Pending", "Accepted", "In Progress" }.Contains(r.ServiceStatus)))
        {
            var oldCity = p.Address!.City;
            if (Db.Addresses.Find(newAddr)!.City != oldCity)
            {
                return Back().WithInput(Request.Form).WithErrors(new Dictionary<string, string> { ["addressID"] = Lang.T("لا يمكن نقل المشروع إلى مدينة أخرى وفيه خدمات قائمة.") });
            }
        }

        p.ProjectName = request.ProjectName!;
        p.StartDate = DateTime.Parse(request.StartDate!);
        p.AddressID = newAddr;
        Db.SaveChanges();

        return RedirectRoute("owner.projects.show", new { project = p.ProjectID }).WithToast(Lang.T("تم حفظ تعديلات المشروع"), System.Net.WebUtility.HtmlEncode(p.ProjectName));
    }

    [HttpDelete("projects/{project:int}", Name = "owner.projects.destroy")]
    public IActionResult Destroy(int project)
    {
        var p = Mine(FindOrFail(Db.Projects.Find(project)));
        var err = ProjectService.Delete(Db, p);
        if (err != null)
        {
            return Back().WithToast(Lang.T("تعذّر حذف المشروع"), err, true);
        }

        return RedirectRoute("owner.projects").WithToast(Lang.T("تم حذف مشروع «") + p.ProjectName + "»", Lang.T("رقم المرجع <bdi>") + System.Net.WebUtility.HtmlEncode(Ref.Project(p)) + "</bdi>");
    }

    [HttpPost("projects/{project:int}/complete", Name = "owner.projects.complete")]
    public IActionResult Complete(int project)
    {
        var p = Mine(FindOrFail(Db.Projects.Find(project)));
        var err = ProjectService.Complete(Db, p);
        if (err != null)
        {
            return Back().WithToast(Lang.T("تعذّر إكمال المشروع"), err, true);
        }

        return RedirectRoute("owner.projects", new { status = "completed" }).WithToast(Lang.T("أصبح «") + p.ProjectName + Lang.T("» من مشاريعك السابقة"), Lang.T("تم إكمال المشروع"));
    }
}
