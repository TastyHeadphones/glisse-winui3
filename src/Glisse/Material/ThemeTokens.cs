using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Glisse;

/// <summary>
/// Reads Glisse design tokens the way CSS custom properties cascade: nearest
/// override wins, then the application's own resources, then a built-in value.
/// </summary>
/// <remarks>
/// Templates reach tokens with <c>{ThemeResource}</c> and need nothing from
/// this class. It exists for the handful of places where a token has to be read
/// in code - a colour that the composition layer needs as a raw
/// <see cref="Color"/>, or a flag that decides whether to build an object at
/// all.
/// </remarks>
internal static class ThemeTokens
{
    /// <summary>
    /// Walks from <paramref name="origin"/> up through every ancestor's
    /// Resources, then the application's, looking for <paramref name="key"/>.
    /// </summary>
    internal static bool TryFind(FrameworkElement? origin, string key, out object? value)
    {
        for (var node = origin; node is not null; node = VisualTreeHelper.GetParent(node) as FrameworkElement)
        {
            if (node.Resources is not null && node.Resources.TryGetValue(key, out value))
            {
                return true;
            }
        }

        var appResources = Application.Current?.Resources;
        if (appResources is not null && appResources.TryGetValue(key, out value))
        {
            return true;
        }

        value = null;
        return false;
    }

    internal static Color Color(FrameworkElement? origin, string key, Color fallback)
    {
        if (!TryFind(origin, key, out var value))
        {
            return fallback;
        }

        return value switch
        {
            Color color => color,
            SolidColorBrush brush => brush.Color,
            _ => fallback,
        };
    }

    /// <summary>
    /// A brush token. Colour tokens are stored twice - as a <see cref="Color"/>
    /// for the composition layer and as a brush for XAML - so a lookup that
    /// lands on the colour is promoted rather than failing.
    /// </summary>
    internal static Brush? Brush(FrameworkElement? origin, string key)
    {
        if (!TryFind(origin, key, out var value))
        {
            return null;
        }

        return value switch
        {
            Brush brush => brush,
            Color color => new SolidColorBrush(color),
            _ => null,
        };
    }

    internal static double Double(FrameworkElement? origin, string key, double fallback)
    {
        return TryFind(origin, key, out var value) && value is double number ? number : fallback;
    }

    internal static bool Boolean(FrameworkElement? origin, string key, bool fallback)
    {
        return TryFind(origin, key, out var value) && value is bool flag ? flag : fallback;
    }

    /// <summary>
    /// The effective <c>--lg-press-stretch</c> for <paramref name="origin"/>.
    /// </summary>
    internal static PressStretch PressStretch(FrameworkElement? origin)
    {
        return Boolean(origin, "GlissePressStretch", true)
            ? Glisse.PressStretch.Normal
            : Glisse.PressStretch.None;
    }
}
