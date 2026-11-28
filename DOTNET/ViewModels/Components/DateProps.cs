using Darana.Support;

namespace Darana.ViewModels.Components;

public class DateProps : ComponentProps
{
    public object? Name { get; set; }
    public object? Label { get; set; }
    public object? Icon { get; set; } = "bi-calendar-event";
    public object? Value { get; set; } = null;
    public object? Min { get; set; } = null;
    public object? Max { get; set; } = null;
    public object? Placeholder { get; set; } = Lang.T("اختر التاريخ");
    public object? Required { get; set; } = true;
    public object? Hint { get; set; } = null;
    public object? Weekday { get; set; } = false;
    public object? Id { get; set; } = null;
    public object? Preview { get; set; } = null;
}
