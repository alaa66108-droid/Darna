using Darana.Support;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Darana.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Darana.ViewModels;

public class AdminAccountViewModel : PersonViewModel
{
    [BindProperty(Name = "jobTitle"), Required(ErrorMessage = "أدخل المسمى الوظيفي."), MinLength(2), MaxLength(80)]
    public string? JobTitle { get; set; }
}

public class AreaViewModel
{
    [BindProperty(Name = "region"), Required(ErrorMessage = "أدخل المنطقة."), MinLength(2), MaxLength(60)]
    public string? Region { get; set; }

    [BindProperty(Name = "city"), Required(ErrorMessage = "أدخل المدينة."), MinLength(2), MaxLength(60)]
    public string? City { get; set; }

    public void Merge()
    {
        Region = (Region ?? "").Trim();
        City = (City ?? "").Trim();
    }

    public void Unique(ModelStateDictionary ms, AppDbContext db, int? ignoreId)
    {
        if (!string.IsNullOrEmpty(City) && db.ServiceAreas.Any(a => a.City == City && a.Region == Region && a.ServiceAreaID != ignoreId))
            ms.AddModelError("city", Lang.T("هذه المدينة مضافة في المنطقة نفسها."));
    }
}

public class PlanViewModel
{
    [BindProperty(Name = "planName"), Required(ErrorMessage = "أدخل اسم الباقة."), MinLength(2), MaxLength(60)]
    public string? PlanName { get; set; }

    [BindProperty(Name = "description"), Required(ErrorMessage = "أدخل وصف الباقة."), MinLength(10, ErrorMessage = "الوصف يتكوّن من 10 أحرف على الأقل."), MaxLength(300)]
    public string? Description { get; set; }

    [BindProperty(Name = "price"), Required(ErrorMessage = "أدخل السعر."), Range(1, 100000, ErrorMessage = "السعر بين 1 و100,000 ر.س.")]
    public decimal? Price { get; set; }

    [BindProperty(Name = "duration"), Required(ErrorMessage = "اختر المدة."), Range(1, 36, ErrorMessage = "المدة بين شهر و36 شهرًا.")]
    public int? Duration { get; set; }

    public void Merge() => PlanName = (PlanName ?? "").Trim();

    public void Unique(ModelStateDictionary ms, AppDbContext db, int? ignoreId)
    {
        if (!string.IsNullOrEmpty(PlanName) && db.SubscriptionPlans.Any(p => p.PlanName == PlanName && p.SubscriptionPlanID != ignoreId))
            ms.AddModelError("planName", Lang.T("توجد باقة بهذا الاسم."));
    }
}

public class ServiceViewModel
{
    [BindProperty(Name = "serviceName"), Required(ErrorMessage = "أدخل اسم الخدمة."), MinLength(2), MaxLength(80)]
    public string? ServiceName { get; set; }

    [BindProperty(Name = "description"), Required(ErrorMessage = "أدخل وصف الخدمة."), MinLength(10, ErrorMessage = "الوصف يتكوّن من 10 أحرف على الأقل."), MaxLength(400)]
    public string? Description { get; set; }

    [BindProperty(Name = "iconClass"), Required, RegularExpression("^bi-[a-z0-9-]+$", ErrorMessage = "اسم الأيقونة يبدأ بـ bi- مثل bi-tools."), MaxLength(40)]
    public string? IconClass { get; set; }

    public void Merge()
    {
        ServiceName = (ServiceName ?? "").Trim();
        var icon = (IconClass ?? "").Trim();
        IconClass = icon == "" ? "bi-tools" : icon;
    }

    public void Unique(ModelStateDictionary ms, AppDbContext db, int? ignoreId)
    {
        if (!string.IsNullOrEmpty(ServiceName) && db.Services.Any(s => s.ServiceName == ServiceName && s.ServiceID != ignoreId))
            ms.AddModelError("serviceName", Lang.T("توجد خدمة بهذا الاسم."));
    }
}

public class AdminOwnerViewModel : PersonViewModel
{
    [BindProperty(Name = "password")] public string? Password { get; set; }
    [BindProperty(Name = "password_confirmation")] public string? PasswordConfirmation { get; set; }
    [BindProperty(Name = "accountStatus"), Required, RegularExpression("^(Active|Suspended)$")] public string? AccountStatus { get; set; }

    [BindProperty(Name = "region")] public string? Region { get; set; }
    [BindProperty(Name = "city")] public string? City { get; set; }
    [BindProperty(Name = "district")] public string? District { get; set; }
    [BindProperty(Name = "street")] public string? Street { get; set; }
    [BindProperty(Name = "postalCode")] public string? PostalCode { get; set; }

    public void StoreRules(ModelStateDictionary ms, AppDbContext db)
    {
        DaranaRequest.PersonRules(ms, db, FirstName, LastName, Email, PhoneNumber, DOB);
        DaranaRequest.PasswordRules(ms, Password, PhoneNumber, Email);
        StatusRule(ms);
        DaranaRequest.ConfirmRules(ms, Password, PasswordConfirmation);
        DaranaRequest.AddressRules(ms, db, Region, City, District, Street, PostalCode);
    }

    public void UpdateRules(ModelStateDictionary ms, AppDbContext db, int ownerId)
    {
        DaranaRequest.PersonRules(ms, db, FirstName, LastName, Email, PhoneNumber, DOB, "HomeOwner", ownerId);
        StatusRule(ms);
        if (!string.IsNullOrWhiteSpace(Password))
        {
            DaranaRequest.PasswordRules(ms, Password, PhoneNumber, Email);
            DaranaRequest.ConfirmRules(ms, Password, PasswordConfirmation);
        }
    }

    private void StatusRule(ModelStateDictionary ms)
    {
        if (AccountStatus is not ("Active" or "Suspended")) ms.AddModelError("accountStatus", Lang.T("القيمة المحددة في حقل حالة الحساب غير صالحة."));
    }
}

public class AdminProviderViewModel : ProviderProfileViewModel
{
    [BindProperty(Name = "password")] public string? Password { get; set; }
    [BindProperty(Name = "password_confirmation")] public string? PasswordConfirmation { get; set; }
    [BindProperty(Name = "accountStatus")] public string? AccountStatus { get; set; }
    [BindProperty(Name = "portfolio")] public List<IFormFile>? Portfolio { get; set; }

    public void StoreRules(ModelStateDictionary ms, AppDbContext db)
    {
        DaranaRequest.PersonRules(ms, db, FirstName, LastName, Email, PhoneNumber, DOB);
        DaranaRequest.PasswordRules(ms, Password, PhoneNumber, Email);
        DaranaRequest.ConfirmRules(ms, Password, PasswordConfirmation);
        ProfessionalStepRequest.ProfessionalRules(ms, WhatsappNumber, YearsOfExperince, SocialMediaLink);
        ProfessionalStepRequest.PortfolioRules(ms, Portfolio, true);
    }

    public void UpdateRules(ModelStateDictionary ms, AppDbContext db, int providerId)
    {
        DaranaRequest.PersonRules(ms, db, FirstName, LastName, Email, PhoneNumber, DOB, "ServiceProvider", providerId);
        ProfessionalStepRequest.ProfessionalRules(ms, WhatsappNumber, YearsOfExperince, SocialMediaLink);
        if (AccountStatus is not ("Active" or "Suspended")) ms.AddModelError("accountStatus", Lang.T("القيمة المحددة في حقل حالة الحساب غير صالحة."));
        if (!string.IsNullOrWhiteSpace(Password))
        {
            DaranaRequest.PasswordRules(ms, Password, PhoneNumber, Email);
            DaranaRequest.ConfirmRules(ms, Password, PasswordConfirmation);
        }
    }
}

public class ReportFilterViewModel
{
    [BindProperty(Name = "from")] public string? From { get; set; }
    [BindProperty(Name = "to")] public string? To { get; set; }

    public void Merge()
    {
        From ??= new DateTime(DateTime.Today.Year, 1, 1).ToString("yyyy-MM-dd");
        To ??= DateTime.Today.ToString("yyyy-MM-dd");
    }

    public void Rules(ModelStateDictionary ms)
    {
        if (string.IsNullOrEmpty(From)) ms.AddModelError("from", Lang.T("اختر بداية الفترة."));
        else if (!Regex.IsMatch(From, @"^\d{4}-\d{2}-\d{2}$")) ms.AddModelError("from", Lang.T("اختر بداية الفترة."));
        if (string.IsNullOrEmpty(To)) ms.AddModelError("to", Lang.T("اختر نهاية الفترة."));
        else if (!Regex.IsMatch(To, @"^\d{4}-\d{2}-\d{2}$")) ms.AddModelError("to", Lang.T("اختر نهاية الفترة."));
        else if (ms.ErrorCount == 0)
        {
            var f = DateTime.Parse(From!);
            var t = DateTime.Parse(To);
            if (t < f) ms.AddModelError("to", Lang.T("نهاية الفترة لا تسبق بدايتها."));
            else if ((t - f).TotalDays > 366) ms.AddModelError("to", Lang.T("الفترة لا تزيد عن 366 يومًا."));
        }
    }
}
