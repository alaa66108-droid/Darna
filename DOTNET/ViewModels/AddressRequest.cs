using System.ComponentModel.DataAnnotations;
using Darana.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Darana.ViewModels;

public class AddressRequest : DaranaRequest
{
    [BindProperty(Name = "region"), Required(ErrorMessage = "اختر المنطقة.")]
    public string? Region { get; set; }

    [BindProperty(Name = "city"), Required(ErrorMessage = "اختر المدينة.")]
    public string? City { get; set; }

    [BindProperty(Name = "district"), Required(ErrorMessage = "أدخل اسم الحي."), MinLength(2, ErrorMessage = "أدخل اسم الحي."), MaxLength(80)]
    public string? District { get; set; }

    [BindProperty(Name = "street"), Required(ErrorMessage = "أدخل اسم الشارع."), MinLength(3, ErrorMessage = "أدخل اسم الشارع."), MaxLength(120)]
    public string? Street { get; set; }

    [BindProperty(Name = "postalCode"), Required(ErrorMessage = "الرمز البريدي يتكوّن من 5 أرقام."), RegularExpression(@"^[1-9]\d{4}$", ErrorMessage = "الرمز البريدي يتكوّن من 5 أرقام.")]
    public string? PostalCode { get; set; }

    public void Rules(ModelStateDictionary ms, AppDbContext db) => AddressRules(ms, db, Region, City, District, Street, PostalCode);

    public static Dictionary<string, string> Messages() => AddressMessages();

    public Dictionary<string, string> Validated() => new()
    {
        ["region"] = Region ?? "", ["city"] = City ?? "", ["district"] = District ?? "", ["street"] = Street ?? "", ["postalCode"] = PostalCode ?? "",
    };
}
