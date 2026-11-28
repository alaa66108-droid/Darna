using Darana.Support;

namespace Darana.ViewModels.Components;

public class FieldProps : ComponentProps
{
    public object? Name { get; set; }
    public object? Label { get; set; }
    public object? Icon { get; set; } = null;
    public object? Type { get; set; } = "text";
    public object? Value { get; set; } = null;
    public object? Placeholder { get; set; } = null;
    public object? Required { get; set; } = true;
    public object? Hint { get; set; } = null;
    public object? Id { get; set; } = null;
    public object? Ltr { get; set; } = false;
    public object? ErrorKey { get; set; } = null;
    public object? Area { get; set; } = false;
    public object? Isolated { get; set; } = false;
}
