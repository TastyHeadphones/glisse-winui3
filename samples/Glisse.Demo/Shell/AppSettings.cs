using Microsoft.UI.Xaml;

namespace Glisse.Demo.Shell;

/// <summary>
/// The few choices the gallery remembers while it runs: the theme, and the
/// picture a stage opens with. Nothing is written to disk - a sample that
/// leaves files behind is a sample people hesitate to run.
/// </summary>
internal static class AppSettings
{
    private static ElementTheme _theme = ElementTheme.Default;
    private static Scene _scene = Scene.Aurora;

    internal static event EventHandler? ThemeChanged;

    internal static event EventHandler? SceneChanged;

    internal static ElementTheme Theme
    {
        get => _theme;
        set
        {
            if (_theme == value)
            {
                return;
            }

            _theme = value;
            ThemeChanged?.Invoke(null, EventArgs.Empty);
        }
    }

    /// <summary>The scene every stage starts on, until its own swatch is pressed.</summary>
    internal static Scene Scene
    {
        get => _scene;
        set
        {
            if (_scene == value)
            {
                return;
            }

            _scene = value;
            SceneChanged?.Invoke(null, EventArgs.Empty);
        }
    }
}
