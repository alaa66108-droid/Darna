using Darana.Support;

namespace Darana.ViewModels.Components;

public class SelectProps : ComponentProps
{
    public object? Name { get; set; }
    public object? Label { get; set; }
    public object? Icon { get; set; } = null;
    public object? Options { get; set; } = Php.List();
    public object? Value { get; set; } = null;
    public object? Placeholder { get; set; } = "";
    public object? Required { get; set; } = true;
    public object? Hint { get; set; } = null;
    public object? Id { get; set; } = null;
    public object? FilterBy { get; set; } = null;
    public object? Searchable { get; set; } = false;
    public object? Preview { get; set; } = null;
    public object? Isolated { get; set; } = false;
}
