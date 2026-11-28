using Darana.Support;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using Darana.Support.Rules;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Darana.ViewModels;

public class ProviderProfileViewModel : PersonViewModel
{
    [BindProperty(Name = "whatsappNumber")] public string? WhatsappNumber { get; set; }
    [BindProperty(Name = "yearsOfExperince")] public int? YearsOfExperince { get; set; }
    [BindProperty(Name = "socialMediaLink")] public string? SocialMediaLink { get; set; }

    public new void Merge()
    {
        var link = (SocialMediaLink ?? "").Trim();
        base.Merge();
        WhatsappNumber = Support.Fmt.NormalisePhone(WhatsappNumber);
        SocialMediaLink = link != "" && !Regex.IsMatch(link, "^https?://", RegexOptions.IgnoreCase) ? "https://" + link : (link != "" ? link : null);
    }
}

public class PortfolioUploadViewModel
{
    [BindProperty(Name = "portfolio")] public List<IFormFile>? Portfolio { get; set; }
}

public class OfferingStoreViewModel
{
    [BindProperty(Name = "serviceID"), Required(ErrorMessage = "اختر الخدمة.")] public int? ServiceID { get; set; }

    [BindProperty(Name = "serviceAreaID"), Required(ErrorMessage = "اختر المدينة.")] public int? ServiceAreaID { get; set; }
}

public class ProgressViewModel
{
    [BindProperty(Name = "serviceStatus"), Required(ErrorMessage = "اختر حالة الخدمة."), RegularExpression("^(In Progress|Completed)$", ErrorMessage = "اختر حالة الخدمة.")]
    public string? ServiceStatus { get; set; }

    [BindProperty(Name = "serviceProgress"), Required(ErrorMessage = "اختر نسبة الإنجاز."), Range(0, 100)]
    public int? ServiceProgress { get; set; }
}

public class PaymentViewModel
{
    [BindProperty(Name = "paymentMethod")] public string? PaymentMethod { get; set; }
    [BindProperty(Name = "card_number")] public string? CardNumber { get; set; }
    [BindProperty(Name = "card_expiry")] public string? CardExpiry { get; set; }
    [BindProperty(Name = "card_cvv")] public string? CardCvv { get; set; }
    [BindProperty(Name = "card_name")] public string? CardName { get; set; }

    public void Rules(ModelStateDictionary ms)
    {
        var apple = PaymentMethod == "Apple Pay";

        if (string.IsNullOrEmpty(PaymentMethod) || !new[] { "Mada", "Visa", "Mastercard", "Apple Pay" }.Contains(PaymentMethod))
            ms.AddModelError("paymentMethod", Lang.T("اختر طريقة الدفع."));

        if (apple) return;

        if (string.IsNullOrEmpty(CardNumber)) ms.AddModelError("card_number", Lang.T("أدخل رقم البطاقة."));
        else if (Luhn.Check(CardNumber) is { } luhnError) ms.AddModelError("card_number", luhnError);

        if (string.IsNullOrEmpty(CardExpiry)) ms.AddModelError("card_expiry", Lang.T("أدخل تاريخ الانتهاء."));
        else if (!Regex.IsMatch(CardExpiry, @"^(0[1-9]|1[0-2]) ?/ ?\d{2}$")) ms.AddModelError("card_expiry", Lang.T("تاريخ الانتهاء بالصيغة MM / YY."));
        else
        {
            var parts = Regex.Split(CardExpiry.Trim(), @"\s*/\s*").Select(x => int.Parse(x, CultureInfo.InvariantCulture)).ToArray();
            var end = new DateTime(2000 + parts[1], parts[0], 1).AddMonths(1).AddDays(-1);
            if (end < DateTime.Today) ms.AddModelError("card_expiry", Lang.T("انتهت صلاحية البطاقة."));
        }

        if (string.IsNullOrEmpty(CardCvv)) ms.AddModelError("card_cvv", Lang.T("أدخل رمز التحقق."));
        else if (!Regex.IsMatch(CardCvv, @"^\d{3}$")) ms.AddModelError("card_cvv", Lang.T("رمز التحقق يتكوّن من 3 أرقام."));

        if (string.IsNullOrEmpty(CardName)) ms.AddModelError("card_name", Lang.T("أدخل اسم حامل البطاقة."));
        else if (CardName.Length < 3) ms.AddModelError("card_name", Lang.T("أدخل اسم حامل البطاقة."));
        else if (CardName.Length > 60) ms.AddModelError("card_name", Lang.T("يجب ألا يزيد اسم حامل البطاقة عن 60 حرفًا."));
        else if (!Regex.IsMatch(CardName, DaranaRequest.NamePattern)) ms.AddModelError("card_name", Lang.T("اسم حامل البطاقة يتكوّن من حروف فقط."));
    }
}
