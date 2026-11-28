using Darana.Support;

namespace Darana.ViewModels.Components;

public class PhoneProps : ComponentProps
{
    public object? Name { get; set; } = "phoneNumber";
    public object? Label { get; set; } = Lang.T("رقم الجوال");
    public object? Value { get; set; } = null;
    public object? Whatsapp { get; set; } = false;
    public object? Hint { get; set; } = null;
    public object? Required { get; set; } = true;
}
