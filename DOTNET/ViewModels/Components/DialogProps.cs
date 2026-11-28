using Darana.Support;

namespace Darana.ViewModels.Components;

public class DialogProps : ComponentProps
{
    public object? Id { get; set; }
    public object? Title { get; set; }
    public object? Text { get; set; } = null;
    public object? Tone { get; set; } = "warn";
    public object? Icon { get; set; } = "bi-exclamation-triangle-fill";
    public object? Open { get; set; } = false;
    public object? Width { get; set; } = null;
}
