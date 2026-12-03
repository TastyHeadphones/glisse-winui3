using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace Glisse;

/// <summary>
/// A control that passes its own size down to the controls inside it. Only
/// <see cref="Glisse.Controls.Modal"/> does this today, matching the web
/// library, where a Modal's <c>size</c> sets the height of every Button, Input,
/// Select, Stepper, SegmentedControl and Combobox inside that sets none.
/// </summary>
internal interface ISizeScope
{
    GlisseSize ScopeSize { get; }
}

/// <summary>
/// The numbers behind the shared <c>size</c> prop: 28 / 32 / 40 px, with the
/// padding, corner radius, type and icon size that go with each.
/// </summary>
internal readonly record struct SizeMetrics(
    double Height,
    Thickness Padding,
    CornerRadius CornerRadius,
    double FontSize,
    double IconSize,
    double Gap)
{
    internal static readonly SizeMetrics Small = new(
        Height: 28,
        Padding: new Thickness(12, 0, 12, 0),
        CornerRadius: new CornerRadius(14),
        FontSize: 13,
        IconSize: 14,
        Gap: 5);

    internal static readonly SizeMetrics Medium = new(
        Height: 32,
        Padding: new Thickness(14, 0, 14, 0),
        CornerRadius: new CornerRadius(16),
        FontSize: 13,
        IconSize: 16,
        Gap: 6);

    internal static readonly SizeMetrics Large = new(
        Height: 40,
        Padding: new Thickness(16, 0, 16, 0),
        CornerRadius: new CornerRadius(20),
        FontSize: 14,
        IconSize: 18,
        Gap: 8);

    internal static SizeMetrics For(GlisseSize size) => size switch
    {
        GlisseSize.Small => Small,
        GlisseSize.Large => Large,
        _ => Medium,
    };

    /// <summary>
    /// The metrics a control should use: its own size when it sets one,
    /// otherwise the nearest enclosing scope's, otherwise medium.
    /// </summary>
    internal static SizeMetrics Resolve(FrameworkElement control, GlisseSize declared)
    {
        if (declared != GlisseSize.Inherit)
        {
            return For(declared);
        }

        return For(InheritedSize(control));
    }

    /// <summary>
    /// Walks up for a control that passes a size down. Stops at the first one,
    /// so a Modal inside a Modal behaves the way the markup reads.
    /// </summary>
    internal static GlisseSize InheritedSize(FrameworkElement control)
    {
        for (var node = Up(control); node is not null; node = Up(node))
        {
            if (node is ISizeScope scope && scope.ScopeSize != GlisseSize.Inherit)
            {
                return scope.ScopeSize;
            }
        }

        return GlisseSize.Medium;
    }

    /// <summary>
    /// One step towards the root. The visual tree stops at the top of a popup:
    /// what a popup shows is drawn in a layer of its own and has no visual
    /// parent. Its logical parent is the popup, though, and the popup is in
    /// the template of the control that owns it - which is the way from a
    /// button inside a Modal up to the Modal.
    /// </summary>
    private static DependencyObject? Up(DependencyObject node)
    {
        return VisualTreeHelper.GetParent(node) ?? (node as FrameworkElement)?.Parent;
    }
}
