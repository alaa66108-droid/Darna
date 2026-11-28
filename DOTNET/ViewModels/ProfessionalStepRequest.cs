using Darana.Support;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Darana.Support.Rules;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Darana.ViewModels;

public class ProfessionalStepRequest : DaranaRequest
{
    protected override string[] PhoneFields => new[] { nameof(WhatsappNumber) };

    [BindProperty(Name = "whatsappNumber"), Required(ErrorMessage = "رقم واتساب يجب أن يتكوّن من 9 أرقام."), DaranaMobile("رقم واتساب يجب أن يتكوّن من 9 أرقام.")]
    public string? WhatsappNumber { get; set; }

    [BindProperty(Name = "yearsOfExperince"), Required(ErrorMessage = "اختر عدد سنوات خبرتك."), Range(0, 50, ErrorMessage = "اختر عدد سنوات خبرتك.")]
    public int? YearsOfExperince { get; set; }

    [BindProperty(Name = "socialMediaLink"), Url(ErrorMessage = "صيغة الرابط غير صحيحة."), MaxLength(255)]
    public string? SocialMediaLink { get; set; }

    [BindProperty(Name = "portfolio")]
    public List<IFormFile>? Portfolio { get; set; }

    public override void PrepareForValidation()
    {
        base.PrepareForValidation();
        var link = (SocialMediaLink ?? "").Trim();
        if (link != "" && !Regex.IsMatch(link, "^https?://", RegexOptions.IgnoreCase))
        {
            SocialMediaLink = "https://" + link;
        }
    }

    public void Rules(ModelStateDictionary ms)
    {
        ProfessionalRules(ms, WhatsappNumber, YearsOfExperince, SocialMediaLink);
        PortfolioRules(ms, Portfolio, true);
    }

    public static void ProfessionalRules(ModelStateDictionary ms, string? whatsapp, int? years, string? link)
    {
        var m = ProfessionalMessages();
        if (string.IsNullOrEmpty(whatsapp) || !DaranaMobile.Passes(whatsapp)) ms.AddModelError("whatsappNumber", m["whatsappNumber.required"]);
        if (years == null || years < 0 || years > 50) ms.AddModelError("yearsOfExperince", m["yearsOfExperince.required"]);
        if (!string.IsNullOrEmpty(link) && (!Uri.TryCreate(link, UriKind.Absolute, out _) || link.Length > 255)) ms.AddModelError("socialMediaLink", m["socialMediaLink.url"]);
    }

    public static void PortfolioRules(ModelStateDictionary ms, List<IFormFile>? files, bool required, int already = 0, int maxFiles = 5, int maxKb = 10240)
    {
        var m = ProfessionalMessages();
        var max = maxFiles - already;
        if (files == null || files.Count == 0)
        {
            if (required) ms.AddModelError("portfolio", m["portfolio.required"]);
            return;
        }
        if (files.Count > Math.Max(max, 0)) ms.AddModelError("portfolio", Lang.T("يمكنك رفع ") + maxFiles + Lang.T(" ملفات كحد أقصى"));
        for (var i = 0; i < files.Count; i++)
        {
            var f = files[i];
            var ext = Path.GetExtension(f.FileName).TrimStart('.').ToLowerInvariant();
            if (!new[] { "pdf", "jpg", "jpeg", "png" }.Contains(ext))
            {
                ms.AddModelError("portfolio." + i, m["portfolio.*.mimes"]);
                continue;
            }
            if (f.Length > maxKb * 1024L)
            {
                ms.AddModelError("portfolio." + i, Lang.T("حجم الملف ") + (f.Length / 1048576.0).ToString("0.0") + Lang.T(" ميغابايت يتجاوز الحد المسموح 10 ميغابايت"));
            }
        }
    }

    public static Dictionary<string, string> ProfessionalMessages() => new()
    {
        ["whatsappNumber.required"] = Lang.T("رقم واتساب يجب أن يتكوّن من 9 أرقام."),
        ["yearsOfExperince.required"] = Lang.T("اختر عدد سنوات خبرتك."),
        ["yearsOfExperince.integer"] = Lang.T("اختر عدد سنوات خبرتك."),
        ["yearsOfExperince.between"] = Lang.T("اختر عدد سنوات خبرتك."),
        ["socialMediaLink.url"] = Lang.T("صيغة الرابط غير صحيحة."),
        ["portfolio.required"] = Lang.T("ارفع ملفًا واحدًا على الأقل من أعمالك."),
        ["portfolio.max"] = Lang.T("يمكنك رفع 5 ملفات كحد أقصى"),
        ["portfolio.*.mimes"] = Lang.T("نوع الملف غير مدعوم. المسموح: PDF أو JPG أو PNG"),
        ["portfolio.*.file"] = Lang.T("تعذّر رفع الملف، حاول مرة أخرى."),
        ["portfolio.*.uploaded"] = Lang.T("تعذّر رفع الملف، حاول مرة أخرى."),
    };

    public Dictionary<int, string> PortfolioNames()
    {
        var names = new Dictionary<int, string>();
        for (var i = 0; i < (Portfolio?.Count ?? 0); i++) names[i] = Portfolio![i].FileName;
        return names;
    }
}
