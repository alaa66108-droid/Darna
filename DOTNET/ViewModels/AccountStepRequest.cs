using System.ComponentModel.DataAnnotations;
using Darana.Data;
using Darana.Support.Rules;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Darana.ViewModels;

public class AccountStepRequest : DaranaRequest
{
    protected override string[] PhoneFields => new[] { nameof(PhoneNumber) };

    [BindProperty(Name = "firstName"), Required(ErrorMessage = "أدخل الاسم الأول."), MinLength(2, ErrorMessage = "أدخل الاسم الأول."), MaxLength(50),
     RegularExpression(NamePattern, ErrorMessage = "الاسم يتكوّن من حروف فقط.")]
    public string? FirstName { get; set; }

    [BindProperty(Name = "lastName"), Required(ErrorMessage = "أدخل الاسم الأخير."), MinLength(2, ErrorMessage = "أدخل الاسم الأخير."), MaxLength(50),
     RegularExpression(NamePattern, ErrorMessage = "الاسم يتكوّن من حروف فقط.")]
    public string? LastName { get; set; }

    [BindProperty(Name = "email"), Required(ErrorMessage = "أدخل البريد الإلكتروني."), MaxLength(150, ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة."),
     EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة.")]
    public string? Email { get; set; }

    [BindProperty(Name = "phoneNumber"), Required(ErrorMessage = "رقم الجوال يجب أن يتكوّن من 9 أرقام."), DaranaMobile]
    public string? PhoneNumber { get; set; }

    [BindProperty(Name = "DOB"), Required(ErrorMessage = "أدخل تاريخ الميلاد."), DataType(DataType.Date)]
    public DateTime? DOB { get; set; }

    [BindProperty(Name = "password"), Required(ErrorMessage = "أدخل كلمة المرور."), MinLength(8, ErrorMessage = "يجب ألا تقل كلمة المرور عن 8 أحرف وتضم حرفًا ورقمًا."),
     MaxLength(64, ErrorMessage = "يجب ألا تزيد كلمة المرور عن 64 حرفًا."), NotContainPhoneOrEmail(nameof(PhoneNumber), nameof(Email))]
    public string? Password { get; set; }

    [BindProperty(Name = "password_confirmation"), Required(ErrorMessage = "أكّد كلمة المرور."), Compare(nameof(Password), ErrorMessage = "كلمتا المرور غير متطابقتين.")]
    public string? PasswordConfirmation { get; set; }

    [BindProperty(Name = "terms"), Range(typeof(bool), "true", "true", ErrorMessage = "وافق على شروط الاستخدام وسياسة الخصوصية للمتابعة.")]
    public bool Terms { get; set; }

    public void Rules(ModelStateDictionary ms, AppDbContext db)
    {
        PersonRules(ms, db, FirstName, LastName, Email, PhoneNumber, DOB);
        PasswordRules(ms, Password, PhoneNumber, Email);
        ConfirmRules(ms, Password, PasswordConfirmation);
        if (!Terms) ms.AddModelError("terms", PersonMessages()["terms.accepted"]);
    }

    public static Dictionary<string, string> Messages() => PersonMessages().Concat(PasswordMessages()).ToDictionary(k => k.Key, v => v.Value);
}
