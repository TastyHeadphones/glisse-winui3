using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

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
    /// The backdrop <paramref name="element"/> should magnify: of the marked
    /// elements in the same window, the one nearest to it in the tree.
    /// </summary>
    /// <remarks>
    /// Nearest means sharing the deepest ancestor. A page can then mark its
    /// own scenery - a picture behind one card, say - and the lenses on that
    /// card magnify the picture, while every other lens in the window still
    /// finds the window's backdrop.
    /// </remarks>
    internal static FrameworkElement? For(FrameworkElement element)
    {
        var candidates = new List<FrameworkElement>();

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
                    candidates.Add(candidate);
                }
            }
        }

        if (candidates.Count <= 1)
        {
            return candidates.Count == 0 ? null : candidates[0];
        }

        // How far up from the lens each of its ancestors is.
        var depths = new Dictionary<DependencyObject, int>();
        var depth = 0;

        for (DependencyObject? node = element; node is not null; node = VisualTreeHelper.GetParent(node))
        {
            depths[node] = depth++;
        }

        FrameworkElement? nearest = null;
        var nearestDepth = int.MaxValue;

        foreach (var candidate in candidates)
        {
            // Never an ancestor of the lens: a surface that captured its own
            // ancestor would be capturing itself.
            if (depths.ContainsKey(candidate))
            {
                continue;
            }

            for (DependencyObject? node = candidate; node is not null; node = VisualTreeHelper.GetParent(node))
            {
                if (depths.TryGetValue(node, out var shared))
                {
                    if (shared < nearestDepth)
                    {
                        nearestDepth = shared;
                        nearest = candidate;
                    }

                    break;
                }
            }
        }

        return nearest ?? candidates[0];
    }
}
