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
    /// Resources, then the application's, looking for <paramref name="key"/>
    /// in the theme <paramref name="origin"/> is actually drawn in.
    /// </summary>
    /// <remarks>
    /// <c>ResourceDictionary.TryGetValue</c> answers a themed key in the
    /// application's theme, whatever the element asking is showing. An element
    /// under <c>RequestedTheme="Dark"</c> in a light app would be handed the
    /// light colour - dark ink on a dark surface. So the theme dictionary is
    /// chosen here, by name, from the element's own
    /// <see cref="FrameworkElement.ActualTheme"/>, and only what is not themed
    /// at all is left to the dictionary's own lookup.
    /// </remarks>
    internal static bool TryFind(FrameworkElement? origin, string key, out object? value)
    {
        var theme = ThemeKey(origin);

        for (var node = origin; node is not null; node = Up(node))
        {
            if (node.Resources is { } local && Lookup(local, key, theme, out value))
            {
                return true;
            }
        }

        var appResources = Application.Current?.Resources;
        if (appResources is not null && Lookup(appResources, key, theme, out value))
        {
            return true;
        }

        value = null;
        return false;
    }

    /// <summary>
    /// The parent in the visual tree, or - at the root of a popup, which has
    /// none - the logical parent, so an override set above a popup's owner
    /// still reaches what the popup shows.
    /// </summary>
    private static FrameworkElement? Up(FrameworkElement node)
    {
        return (VisualTreeHelper.GetParent(node) ?? node.Parent) as FrameworkElement;
    }

    /// <summary>The name of the theme dictionary that applies to <paramref name="origin"/>.</summary>
    private static string ThemeKey(FrameworkElement? origin)
    {
        if (SystemPreferences.HighContrast)
        {
            return "HighContrast";
        }

        var theme = origin?.ActualTheme ?? ElementTheme.Default;

        if (theme == ElementTheme.Default)
        {
            theme = Application.Current?.RequestedTheme == ApplicationTheme.Dark
                ? ElementTheme.Dark
                : ElementTheme.Light;
        }

        return theme == ElementTheme.Dark ? "Dark" : "Light";
    }

    private static bool Lookup(ResourceDictionary dictionary, string key, string theme, out object? value)
    {
        return TryThemed(dictionary, key, theme, out value) || dictionary.TryGetValue(key, out value);
    }

    /// <summary>
    /// Looks in the named theme dictionary of <paramref name="dictionary"/>
    /// and of everything merged into it, last merged first, which is the order
    /// XAML itself gives them.
    /// </summary>
    private static bool TryThemed(ResourceDictionary dictionary, string key, string theme, out object? value)
    {
        var themes = dictionary.ThemeDictionaries;

        if (themes.Count > 0)
        {
            // "Default" stands in for any theme a dictionary does not name.
            if (!themes.TryGetValue(theme, out var entry))
            {
                themes.TryGetValue("Default", out entry);
            }

            if (entry is ResourceDictionary themed && themed.TryGetValue(key, out value))
            {
                return true;
            }
        }

        var merged = dictionary.MergedDictionaries;

        for (var index = merged.Count - 1; index >= 0; index--)
        {
            if (TryThemed(merged[index], key, theme, out value))
            {
                return true;
            }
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
