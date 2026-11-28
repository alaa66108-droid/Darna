using Darana.Support;

namespace Darana.ViewModels.Components;

public class RateProps : ComponentProps
{
    public object? Name { get; set; }
    public object? Label { get; set; }
    public object? Value { get; set; } = null;
}
