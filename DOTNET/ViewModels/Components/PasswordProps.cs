using Darana.Support;

namespace Darana.ViewModels.Components;

public class PasswordProps : ComponentProps
{
    public object? Name { get; set; } = "password";
    public object? Label { get; set; } = Lang.T("كلمة المرور");
    public object? Meter { get; set; } = false;
    public object? Placeholder { get; set; } = "••••••••";
    public object? Autocomplete { get; set; } = "new-password";
    public object? Minlength { get; set; } = 8;
    public object? Id { get; set; } = null;
    public object? Required { get; set; } = true;
}
