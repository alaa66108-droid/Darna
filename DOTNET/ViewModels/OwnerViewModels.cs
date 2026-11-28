using Darana.Support;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Darana.ViewModels;

public class PersonViewModel
{
    [BindProperty(Name = "firstName")] public string? FirstName { get; set; }
    [BindProperty(Name = "lastName")] public string? LastName { get; set; }
    [BindProperty(Name = "email")] public string? Email { get; set; }
    [BindProperty(Name = "phoneNumber")] public string? PhoneNumber { get; set; }
    [BindProperty(Name = "DOB"), DataType(DataType.Date)] public DateTime? DOB { get; set; }

    public void Merge()
    {
        PhoneNumber = Support.Fmt.NormalisePhone(PhoneNumber);
        Email = (Email ?? "").Trim().ToLowerInvariant();
    }
}

public class ChangePasswordViewModel
{
    [BindProperty(Name = "current_password"), Required(ErrorMessage = "أدخل كلمة المرور الحالية.")]
    public string? CurrentPassword { get; set; }

    [BindProperty(Name = "password")] public string? Password { get; set; }

    [BindProperty(Name = "password_confirmation")] public string? PasswordConfirmation { get; set; }

    public void Rules(ModelStateDictionary ms, string currentHash, string? phone, string? email)
    {
        if (string.IsNullOrEmpty(CurrentPassword)) ms.AddModelError("current_password", Lang.T("أدخل كلمة المرور الحالية."));
        else if (!BCrypt.Net.BCrypt.Verify(CurrentPassword, currentHash)) ms.AddModelError("current_password", Lang.T("كلمة المرور الحالية غير صحيحة."));

        DaranaRequest.PasswordRules(ms, Password, phone, email);
        if (Password != null && Password == CurrentPassword) ms.AddModelError("password", Lang.T("اختر كلمة مرور مختلفة عن الحالية."));
        DaranaRequest.ConfirmRules(ms, Password, PasswordConfirmation);
    }
}

public class ConfirmEmailViewModel
{
    [BindProperty(Name = "confirm_email"), Required(ErrorMessage = "اكتب بريدك الإلكتروني لتأكيد الحذف.")]
    public string? ConfirmEmail { get; set; }

    public void Rules(ModelStateDictionary ms, string email)
    {
        if (string.IsNullOrEmpty(ConfirmEmail)) ms.AddModelError("confirm_email", Lang.T("اكتب بريدك الإلكتروني لتأكيد الحذف."));
        else if (ConfirmEmail.Trim().ToLowerInvariant() != email.ToLowerInvariant()) ms.AddModelError("confirm_email", Lang.T("اكتب بريدك الإلكتروني كما هو لتأكيد الحذف."));
    }
}

public class AppointmentStoreViewModel
{
    [BindProperty(Name = "serviceOfferingID"), Required] public int? ServiceOfferingID { get; set; }

    [BindProperty(Name = "projectID"), Required(ErrorMessage = "اختر أحد مشاريعك النشطة.")] public int? ProjectID { get; set; }

    [BindProperty(Name = "appointmentDate"), Required(ErrorMessage = "اختر تاريخ الموعد."), RegularExpression(@"^\d{4}-\d{2}-\d{2}$", ErrorMessage = "اختر تاريخ الموعد.")]
    public string? AppointmentDate { get; set; }

    [BindProperty(Name = "appointmentTime"), Required(ErrorMessage = "اختر وقت الموعد."), RegularExpression(@"^\d{2}:\d{2}$", ErrorMessage = "اختر وقت الموعد.")]
    public string? AppointmentTime { get; set; }

    [BindProperty(Name = "description"), MaxLength(500, ErrorMessage = "يجب ألا يزيد الوصف عن 500 حرف.")]
    public string? Description { get; set; }
}

public class RequestStoreViewModel
{
    [BindProperty(Name = "serviceOfferingID"), Required] public int? ServiceOfferingID { get; set; }

    [BindProperty(Name = "projectID"), Required(ErrorMessage = "اختر أحد مشاريعك النشطة.")] public int? ProjectID { get; set; }

    [BindProperty(Name = "startDate"), Required(ErrorMessage = "اختر تاريخ بدء الخدمة."), RegularExpression(@"^\d{4}-\d{2}-\d{2}$", ErrorMessage = "اختر تاريخ بدء الخدمة.")]
    public string? StartDate { get; set; }
}

public class AddressPickViewModel
{
    [BindProperty(Name = "addressID"), Required(ErrorMessage = "اختر عنوان المشروع أو أضف عنوانًا جديدًا.")]
    public int? AddressID { get; set; }
}

public class RatingStoreViewModel
{
    private const string M = "اختر تقييمًا من 1 إلى 5.";

    [BindProperty(Name = "qualityRating"), Required(ErrorMessage = M), Range(1, 5, ErrorMessage = M)] public int? QualityRating { get; set; }
    [BindProperty(Name = "timeRating"), Required(ErrorMessage = M), Range(1, 5, ErrorMessage = M)] public int? TimeRating { get; set; }
    [BindProperty(Name = "costRating"), Required(ErrorMessage = M), Range(1, 5, ErrorMessage = M)] public int? CostRating { get; set; }
}
