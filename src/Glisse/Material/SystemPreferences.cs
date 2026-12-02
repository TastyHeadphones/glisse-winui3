using Windows.UI.ViewManagement;

namespace Glisse;

/// <summary>
/// The accessibility preferences Glisse answers without being configured:
/// glass turns opaque under reduced transparency or high contrast, and its
/// springs settle at once under reduced motion.
/// </summary>
internal static class SystemPreferences
{
    private static readonly Lazy<UISettings> LazyUISettings = new(() => new UISettings());
    private static readonly Lazy<AccessibilitySettings> LazyAccessibility =
        new(() => new AccessibilitySettings());

    /// <summary>
    /// False when the user turned transparency effects off. The web library's
    /// <c>prefers-reduced-transparency</c>.
    /// </summary>
    internal static bool TransparencyEnabled
    {
        get
        {
            try
            {
                return LazyUISettings.Value.AdvancedEffectsEnabled;
            }
            catch (Exception)
            {
                return true;
            }
        }
    }

    /// <summary>
    /// False when the user turned animations off. The web library's
    /// <c>prefers-reduced-motion</c>; springs then jump to their final value.
    /// </summary>
    internal static bool AnimationsEnabled
    {
        get
        {
            try
            {
                return LazyUISettings.Value.AnimationsEnabled;
            }
            catch (Exception)
            {
                return true;
            }
        }
    }

    /// <summary>The web library's <c>prefers-contrast: more</c>.</summary>
    internal static bool HighContrast
    {
        get
        {
            try
            {
                return LazyAccessibility.Value.HighContrast;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    /// <summary>Glass draws as an opaque surface rather than sampling a backdrop.</summary>
    internal static bool GlassIsOpaque => HighContrast || !TransparencyEnabled;
}
