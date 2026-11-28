using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Darana.Data;
using Darana.Models;
using Darana.Support;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Darana.ViewModels;

public class ProjectDetailsRequest : DaranaRequest
{
    [BindProperty(Name = "projectName"), Required(ErrorMessage = "أدخل اسم المشروع للمتابعة."),
     MinLength(3, ErrorMessage = "اسم المشروع يتكوّن من 3 أحرف على الأقل."), MaxLength(80, ErrorMessage = "اسم المشروع لا يزيد عن 80 حرفًا.")]
    public string? ProjectName { get; set; }

    [BindProperty(Name = "startDate"), Required(ErrorMessage = "اختر تاريخ البدء."), RegularExpression(@"^\d{4}-\d{2}-\d{2}$", ErrorMessage = "اختر تاريخ البدء.")]
    public string? StartDate { get; set; }

    public override void PrepareForValidation()
    {
        ProjectName = Regex.Replace(ProjectName ?? "", @"\s+", " ").Trim();
    }

    public void Rules(ModelStateDictionary ms, AppDbContext db, HomeOwner owner, Project? project = null)
    {
        var exceptId = project?.ProjectID;
        var keepDate = project?.StartDate.ToString("yyyy-MM-dd");
        if (!string.IsNullOrEmpty(ProjectName))
        {
            var q = db.Projects.Where(p => p.HomeOwnerID == owner.HomeOwnerID && p.ProjectStatus != "Deleted" && p.ProjectName == ProjectName);
            if (exceptId != null) q = q.Where(p => p.ProjectID != exceptId);
            if (q.Any()) ms.AddModelError("projectName", Lang.T("لديك مشروع بهذا الاسم."));
        }
        if (!string.IsNullOrEmpty(StartDate) && StartDate != keepDate && string.CompareOrdinal(StartDate, DateTime.Today.ToString("yyyy-MM-dd")) < 0)
        {
            ms.AddModelError("startDate", Lang.T("لا يمكن أن يكون تاريخ البدء قبل تاريخ اليوم (") + DaDate.Today() + ").");
        }
    }

    public static Dictionary<string, string> Messages() => new()
    {
        ["projectName.required"] = Lang.T("أدخل اسم المشروع للمتابعة."),
        ["projectName.min"] = Lang.T("اسم المشروع يتكوّن من 3 أحرف على الأقل."),
        ["projectName.max"] = Lang.T("اسم المشروع لا يزيد عن 80 حرفًا."),
        ["startDate.required"] = Lang.T("اختر تاريخ البدء."),
        ["startDate.date_format"] = Lang.T("اختر تاريخ البدء."),
    };
}
