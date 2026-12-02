using Microsoft.UI.Xaml;

namespace Glisse;

/// <summary>
/// Marks the element a lens magnifies.
/// </summary>
/// <remarks>
/// <para>
/// Ordinary glass needs no marking: the compositor's backdrop brush hands a
/// surface whatever is behind it. A lens cannot use that brush, because the
/// compositor refuses outright to transform one - "backdrop brushes cannot be
/// transformed" - and sampling it is fixed to the screen's own pixels, so
/// scaling the surface that paints with it magnifies nothing.
/// </para>
/// <para>
/// A lens therefore captures a named element's pixels instead, through a
/// <c>CompositionVisualSurface</c>, and that capture can be scaled freely.
/// The web library works the same way and for the same reason: CSS
/// <c>backdrop-filter</c> cannot magnify either, so Glisse asks for an element
/// to be marked <c>data-glisse-backdrop</c> and reads its pixels. This is the
/// WinUI spelling of that attribute.
/// </para>
/// <para>
/// Mark the scenery, never an ancestor of the glass: a surface that captured
/// its own ancestor would be capturing itself.
/// </para>
/// <example>
/// <code lang="xml">
/// &lt;Grid&gt;
///     &lt;local:Scenery glisse:GlassBackdrop.IsSource="True" /&gt;
///     &lt;glisse:Glass Zoom="1.6" /&gt;
/// &lt;/Grid&gt;
/// </code>
/// </example>
/// <para>
/// This is a class rather than a static holder because WinUI resolves an
/// attached property through its owner's XAML metadata, and a static class has
/// none: markup that set the property would fail at load with "no such
/// interface supported".
/// </para>
/// </remarks>
public sealed partial class GlassBackdrop : DependencyObject
{
    /// <summary>
    /// Every element currently marked. There is normally one per window, so a
    /// list scanned on a rebuild costs nothing and avoids holding a window
    /// alive the way a dictionary keyed by XamlRoot would.
    /// </summary>
    private static readonly List<WeakReference<FrameworkElement>> Marked = [];

    public static readonly DependencyProperty IsSourceProperty = DependencyProperty.RegisterAttached(
        "IsSource",
        typeof(bool),
        typeof(GlassBackdrop),
        new PropertyMetadata(false, OnIsSourceChanged));

    public static bool GetIsSource(FrameworkElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsSourceProperty);
    }

    public static void SetIsSource(FrameworkElement element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsSourceProperty, value);
    }

    private static void OnIsSourceChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        if (sender is not FrameworkElement element)
        {
            return;
        }

        lock (Marked)
        {
            Marked.RemoveAll(entry => !entry.TryGetTarget(out var held) || ReferenceEquals(held, element));

            if ((bool)args.NewValue)
            {
                Marked.Add(new WeakReference<FrameworkElement>(element));
            }
        }
    }

    /// <summary>
    /// The backdrop <paramref name="element"/> should magnify: the marked
    /// element in the same window, if there is one.
    /// </summary>
    internal static FrameworkElement? For(FrameworkElement element)
    {
        lock (Marked)
        {
            for (var i = Marked.Count - 1; i >= 0; i--)
            {
                if (!Marked[i].TryGetTarget(out var candidate))
                {
                    Marked.RemoveAt(i);
                    continue;
                }

                if (candidate.XamlRoot is not null
                    && ReferenceEquals(candidate.XamlRoot, element.XamlRoot))
                {
                    return candidate;
                }
            }
        }

        return null;
    }
}
