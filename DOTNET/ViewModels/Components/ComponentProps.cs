using System.Text.Encodings.Web;
using Darana.Support;

namespace Darana.ViewModels.Components;

public abstract class ComponentProps
{
    public object? Slot { get; set; }

    public PhpArray Attributes { get; set; } = new();

    public string AttributesHtml() => Render(Attributes);

    public string MergeAttributes(PhpArray defaults)
    {
        var merged = new PhpArray();
        foreach (var (k, v) in defaults.Pairs()) merged[k] = v;
        foreach (var (k, v) in Attributes.Pairs())
        {
            merged[k] = Convert.ToString(k) == "class" && merged.ContainsKey(k) ? merged[k] + " " + v : v;
        }

        return Render(merged);
    }

    private static string Render(PhpArray a) =>
        string.Join(" ", a.Pairs().Select(p => p.Value is true or "" ? Convert.ToString(p.Key) : Convert.ToString(p.Key) + "=\"" + HtmlEncoder.Default.Encode(Convert.ToString(p.Value) ?? "") + "\""));
}
