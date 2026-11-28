using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace Darana.ViewModels;

public class LoginViewModel
{
    [BindProperty(Name = "email"), Required(ErrorMessage = "أدخل البريد الإلكتروني."), EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة.")]
    public string? Email { get; set; }

    [BindProperty(Name = "password"), Required(ErrorMessage = "أدخل كلمة المرور.")]
    public string? Password { get; set; }

    public void Merge() => Email = (Email ?? "").Trim().ToLowerInvariant();
}

public class ForgotPasswordViewModel
{
    [BindProperty(Name = "email"), Required(ErrorMessage = "أدخل البريد الإلكتروني."), EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة.")]
    public string? Email { get; set; }

    public void Merge() => Email = (Email ?? "").Trim().ToLowerInvariant();
}

public class ResetPasswordViewModel
{
    [BindProperty(Name = "password"), Required(ErrorMessage = "أدخل كلمة المرور.")]
    public string? Password { get; set; }

    [BindProperty(Name = "password_confirmation"), Required(ErrorMessage = "أكّد كلمة المرور."), Compare(nameof(Password), ErrorMessage = "كلمتا المرور غير متطابقتين.")]
    public string? PasswordConfirmation { get; set; }
}

public class ChooseTypeViewModel
{
    [BindProperty(Name = "type"), Required(ErrorMessage = "اختر نوع الحساب."), RegularExpression("^(owner|provider)$", ErrorMessage = "اختر نوع الحساب.")]
    public string? Type { get; set; }
}
