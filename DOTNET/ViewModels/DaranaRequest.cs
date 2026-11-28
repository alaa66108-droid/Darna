using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Darana.Data;
using Darana.Support;
using Darana.Support.Rules;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;

namespace Darana.ViewModels;

public abstract class DaranaRequest
{
    protected virtual string[] PhoneFields => Array.Empty<string>();

    public virtual bool Authorize() => true;

    public virtual IReadOnlyDictionary<string, string> Attributes() => Support.Validation.ValidationLang.Attributes;

    public virtual void PrepareForValidation()
    {
        foreach (var f in PhoneFields)
        {
            var p = GetType().GetProperty(f);
            if (p != null && p.GetValue(this) is string v)
            {
                p.SetValue(this, Fmt.NormalisePhone(v));
            }
        }
        var email = GetType().GetProperty("Email");
        if (email != null && email.GetValue(this) is string e)
        {
            email.SetValue(this, e.Trim().ToLowerInvariant());
        }
    }

    public const string NamePattern = @"^[\p{IsArabic}\p{Mn}A-Za-z\s\-]+$";

    public static void NameRules(ModelStateDictionary ms, string key, string? value, string requiredMessage)
    {
        if (string.IsNullOrWhiteSpace(value)) { ms.AddModelError(key, requiredMessage); return; }
        if (value.Length < 2) { ms.AddModelError(key, requiredMessage); return; }
        if (value.Length > 50) { ms.AddModelError(key, Lang.T("يجب ألا يزيد ") + Support.Validation.ValidationLang.Attr(key) + Lang.T(" عن 50 حرفًا.")); return; }
        if (!Regex.IsMatch(value, NamePattern)) ms.AddModelError(key, Lang.T("الاسم يتكوّن من حروف فقط."));
    }

    public static void PasswordRules(ModelStateDictionary ms, string? password, string? phone, string? email, string field = "password")
    {
        var m = PasswordMessages(field);
        if (string.IsNullOrEmpty(password)) { ms.AddModelError(field, m[field + ".required"]); return; }
        if (password.Length < 8) { ms.AddModelError(field, m[field + ".min"]); return; }
        if (password.Length > 64) { ms.AddModelError(field, m[field + ".max"]); return; }
        if (!Regex.IsMatch(password, @"\p{L}") || !Regex.IsMatch(password, @"\d")) { ms.AddModelError(field, m[field + ".regex"]); return; }
        var err = NotContainPhoneOrEmail.Check(password, phone, email);
        if (err != null) ms.AddModelError(field, err);
    }

    public static void ConfirmRules(ModelStateDictionary ms, string? password, string? confirmation, string field = "password")
    {
        var m = PasswordMessages(field);
        if (string.IsNullOrEmpty(confirmation)) { ms.AddModelError(field + "_confirmation", m[field + "_confirmation.required"]); return; }
        if (confirmation != password) ms.AddModelError(field + "_confirmation", m[field + "_confirmation.same"]);
    }

    public static Dictionary<string, string> PasswordMessages(string field = "password")
    {
        const string m = Lang.T("يجب ألا تقل كلمة المرور عن 8 أحرف وتضم حرفًا ورقمًا.");
        return new()
        {
            [field + ".required"] = Lang.T("أدخل كلمة المرور."),
            [field + ".min"] = m,
            [field + ".max"] = Lang.T("يجب ألا تزيد كلمة المرور عن 64 حرفًا."),
            [field + ".regex"] = m,
            [field + "_confirmation.required"] = Lang.T("أكّد كلمة المرور."),
            [field + "_confirmation.same"] = Lang.T("كلمتا المرور غير متطابقتين."),
        };
    }

    public static void AddressRules(ModelStateDictionary ms, AppDbContext db, string? region, string? city, string? district, string? street, string? postalCode)
    {
        var msg = AddressMessages();
        var regions = db.ServiceAreas.Select(a => a.Region).Distinct().ToList();
        if (string.IsNullOrEmpty(region)) ms.AddModelError("region", msg["region.required"]);
        else if (!regions.Contains(region)) ms.AddModelError("region", msg["region.in"]);
        if (string.IsNullOrEmpty(city)) ms.AddModelError("city", msg["city.required"]);
        else if (!db.ServiceAreas.Any(a => a.Region == region && a.City == city)) ms.AddModelError("city", Lang.T("اختر المدينة."));
        if (string.IsNullOrWhiteSpace(district)) ms.AddModelError("district", msg["district.required"]);
        else if (district.Length < 2) ms.AddModelError("district", msg["district.min"]);
        else if (district.Length > 80) ms.AddModelError("district", Lang.T("يجب ألا يزيد الحي عن 80 حرفًا."));
        if (string.IsNullOrWhiteSpace(street)) ms.AddModelError("street", msg["street.required"]);
        else if (street.Length < 3) ms.AddModelError("street", msg["street.min"]);
        else if (street.Length > 120) ms.AddModelError("street", Lang.T("يجب ألا يزيد الشارع عن 120 حرفًا."));
        if (string.IsNullOrEmpty(postalCode)) ms.AddModelError("postalCode", msg["postalCode.required"]);
        else if (!Regex.IsMatch(postalCode, @"^[1-9]\d{4}$")) ms.AddModelError("postalCode", msg["postalCode.regex"]);
    }

    public static Dictionary<string, string> AddressMessages() => new()
    {
        ["region.required"] = Lang.T("اختر المنطقة."),
        ["region.in"] = Lang.T("اختر المنطقة."),
        ["city.required"] = Lang.T("اختر المدينة."),
        ["district.required"] = Lang.T("أدخل اسم الحي."),
        ["district.min"] = Lang.T("أدخل اسم الحي."),
        ["street.required"] = Lang.T("أدخل اسم الشارع."),
        ["street.min"] = Lang.T("أدخل اسم الشارع."),
        ["postalCode.required"] = Lang.T("الرمز البريدي يتكوّن من 5 أرقام."),
        ["postalCode.regex"] = Lang.T("الرمز البريدي يتكوّن من 5 أرقام."),
    };

    public static Dictionary<string, string> PersonMessages() => new()
    {
        ["firstName.required"] = Lang.T("أدخل الاسم الأول."),
        ["firstName.min"] = Lang.T("أدخل الاسم الأول."),
        ["firstName.regex"] = Lang.T("الاسم يتكوّن من حروف فقط."),
        ["lastName.required"] = Lang.T("أدخل الاسم الأخير."),
        ["lastName.min"] = Lang.T("أدخل الاسم الأخير."),
        ["lastName.regex"] = Lang.T("الاسم يتكوّن من حروف فقط."),
        ["email.required"] = Lang.T("أدخل البريد الإلكتروني."),
        ["email.email"] = Lang.T("صيغة البريد الإلكتروني غير صحيحة."),
        ["email.max"] = Lang.T("صيغة البريد الإلكتروني غير صحيحة."),
        ["phoneNumber.required"] = Lang.T("رقم الجوال يجب أن يتكوّن من 9 أرقام."),
        ["DOB.required"] = Lang.T("أدخل تاريخ الميلاد."),
        ["DOB.date"] = Lang.T("أدخل تاريخ الميلاد."),
        ["DOB.before_or_equal"] = Lang.T("يجب ألا يقل عمرك عن 18 سنة."),
        ["DOB.after"] = Lang.T("أدخل تاريخ ميلاد صحيحًا."),
        ["terms.accepted"] = Lang.T("وافق على شروط الاستخدام وسياسة الخصوصية للمتابعة."),
        ["terms.required"] = Lang.T("وافق على شروط الاستخدام وسياسة الخصوصية للمتابعة."),
    };

    public static void PersonRules(ModelStateDictionary ms, AppDbContext db, string? firstName, string? lastName, string? email, string? phoneNumber,
        DateTime? dob, string? table = null, int? id = null, bool checkDob = true, bool phoneUniqueAcrossActors = true)
    {
        var m = PersonMessages();
        NameRules(ms, "firstName", firstName, m["firstName.required"]);
        NameRules(ms, "lastName", lastName, m["lastName.required"]);
        if (string.IsNullOrWhiteSpace(email)) ms.AddModelError("email", m["email.required"]);
        else if (email.Length > 150) ms.AddModelError("email", m["email.max"]);
        else if (!new EmailAddressAttribute().IsValid(email) || !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) ms.AddModelError("email", m["email.email"]);
        else if (Actor.EmailTaken(db, email, table, id)) ms.AddModelError("email", Lang.T("البريد الإلكتروني مسجّل مسبقًا."));
        if (string.IsNullOrEmpty(phoneNumber)) ms.AddModelError("phoneNumber", m["phoneNumber.required"]);
        else if (!DaranaMobile.Passes(phoneNumber)) ms.AddModelError("phoneNumber", Lang.T("رقم الجوال يجب أن يتكوّن من 9 أرقام."));
        else if (phoneUniqueAcrossActors && Actor.PhoneTaken(db, phoneNumber, table, id)) ms.AddModelError("phoneNumber", Lang.T("رقم الجوال مسجّل مسبقًا."));
        if (checkDob)
        {
            if (dob == null) ms.AddModelError("DOB", m["DOB.required"]);
            else if (dob.Value.Date <= new DateTime(1940, 1, 1)) ms.AddModelError("DOB", m["DOB.after"]);
            else if (dob.Value.Date > DateTime.Today.AddYears(-18)) ms.AddModelError("DOB", m["DOB.before_or_equal"]);
        }
    }
}
