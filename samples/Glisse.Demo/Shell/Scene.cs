using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Glisse.Demo.Shell;

/// <summary>
/// The pictures a stage can put behind an example. Each is an original scene
/// drawn in XAML shapes - gradients and curves, no photographs - so the
/// gallery ships nothing it does not own and every scene scales to any stage.
/// </summary>
public enum Scene
{
    /// <summary>Deep blue with drifting light. Dark.</summary>
    Aurora,

    /// <summary>A low sun over dunes. Dark.</summary>
    Dusk,

    /// <summary>Layered water. Dark.</summary>
    Lagoon,

    /// <summary>Pale hills under a morning sky. The one light scene.</summary>
    Meadow,

    /// <summary>No picture: the app's own ground, in the app's theme.</summary>
    Plain,
}

internal static class Scenes
{
    internal static readonly Scene[] All = [Scene.Aurora, Scene.Dusk, Scene.Lagoon, Scene.Meadow, Scene.Plain];

    internal static string Name(Scene scene) => scene.ToString();

    /// <summary>
    /// The theme content should take over a scene. Glass picks up whatever is
    /// behind it, so text over a dark picture has to be light whatever the
    /// app's theme is, and the other way round. Plain follows the app.
    /// </summary>
    internal static ElementTheme Theme(Scene scene) => scene switch
    {
        Scene.Meadow => ElementTheme.Light,
        Scene.Plain => ElementTheme.Default,
        _ => ElementTheme.Dark,
    };

    internal static Scene Parse(string? text, Scene fallback)
    {
        return Enum.TryParse<Scene>(text, ignoreCase: true, out var scene) ? scene : fallback;
    }

    /// <summary>A two-stop summary of the scene, for its swatch.</summary>
    internal static Brush Swatch(Scene scene)
    {
        var (from, to) = scene switch
        {
            Scene.Aurora => (Color.FromArgb(255, 0x2B, 0x5B, 0xFF), Color.FromArgb(255, 0xC0, 0x3A, 0xA8)),
            Scene.Dusk => (Color.FromArgb(255, 0x4A, 0x1F, 0x6E), Color.FromArgb(255, 0xFF, 0x8A, 0x4C)),
            Scene.Lagoon => (Color.FromArgb(255, 0x0B, 0x3D, 0x5C), Color.FromArgb(255, 0x2F, 0xD4, 0xC4)),
            Scene.Meadow => (Color.FromArgb(255, 0xBF, 0xE3, 0xFF), Color.FromArgb(255, 0xA9, 0xDD, 0x9A)),
            _ => (Color.FromArgb(255, 0xE9, 0xE9, 0xEE), Color.FromArgb(255, 0x8E, 0x8E, 0x93)),
        };

        var brush = new LinearGradientBrush
        {
            StartPoint = new Windows.Foundation.Point(0, 0),
            EndPoint = new Windows.Foundation.Point(1, 1),
        };

        brush.GradientStops.Add(new GradientStop { Color = from, Offset = 0 });
        brush.GradientStops.Add(new GradientStop { Color = to, Offset = 1 });
        return brush;
    }
}
