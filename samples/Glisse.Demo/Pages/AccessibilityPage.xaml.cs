using Microsoft.UI.Xaml.Controls;
using Windows.UI.ViewManagement;

namespace Glisse.Demo.Pages;

public sealed partial class AccessibilityPage : UserControl
{
    public AccessibilityPage()
    {
        InitializeComponent();
        Describe();
    }

    /// <summary>
    /// Reads the same system settings the library reads. They are asked for
    /// here rather than through Glisse because answering them is the library's
    /// job, not part of its public surface.
    /// </summary>
    private void Describe()
    {
        var transparency = true;
        var animations = true;
        var highContrast = false;

        try
        {
            var settings = new UISettings();
            transparency = settings.AdvancedEffectsEnabled;
            animations = settings.AnimationsEnabled;
            highContrast = new AccessibilitySettings().HighContrast;
        }
        catch (Exception)
        {
            // Older or trimmed Windows installs may not answer; the defaults
            // above are the permissive ones.
        }

        TransparencyText.Text = transparency
            ? "Transparency is on, so glass frosts and refracts its backdrop."
            : "Transparency is off, so every glass surface falls back to an opaque fill of its own tint.";

        MotionText.Text = animations
            ? "Animations are on, so presses stretch, thumbs spring and overlays grow."
            : "Animations are off, so everything moves straight to its final state with no spring and no sweep.";

        ContrastText.Text = highContrast
            ? "High contrast is on, so the glass is opaque, the rim is a definite edge, and the system's own colours are used throughout."
            : "High contrast is off.";
    }
}
