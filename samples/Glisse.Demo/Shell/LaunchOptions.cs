using Microsoft.UI.Xaml;

namespace Glisse.Demo.Shell;

/// <summary>
/// What the command line asked for. Every option is a deep link of a kind:
/// <c>--page slider --theme dark</c> opens straight on the slider, dark, which
/// is how the screenshots in the README are taken and how a bug report can say
/// exactly where to look.
/// </summary>
internal sealed record LaunchOptions(
    string Page,
    ElementTheme Theme,
    Scene Scene,
    bool ShowSource,
    double Scroll,
    int Width,
    int Height)
{
    internal static LaunchOptions Parse(string[] arguments)
    {
        var page = Catalog.Home;
        var theme = ElementTheme.Default;
        var scene = Scene.Aurora;
        var source = false;
        var scroll = 0d;
        var width = 1320;
        var height = 880;

        for (var i = 0; i < arguments.Length; i++)
        {
            var value = i + 1 < arguments.Length ? arguments[i + 1] : null;

            switch (arguments[i].ToLowerInvariant())
            {
                case "--page" when value is not null:
                    page = value;
                    i++;
                    break;

                case "--theme" when value is not null:
                    theme = value.ToLowerInvariant() switch
                    {
                        "light" => ElementTheme.Light,
                        "dark" => ElementTheme.Dark,
                        _ => ElementTheme.Default,
                    };
                    i++;
                    break;

                case "--scene" when value is not null:
                    scene = Scenes.Parse(value, scene);
                    i++;
                    break;

                case "--scroll" when value is not null && double.TryParse(value, out var offset):
                    scroll = offset;
                    i++;
                    break;

                case "--width" when value is not null && int.TryParse(value, out var w):
                    width = w;
                    i++;
                    break;

                case "--height" when value is not null && int.TryParse(value, out var h):
                    height = h;
                    i++;
                    break;

                case "--source":
                    source = true;
                    break;
            }
        }

        return new LaunchOptions(page, theme, scene, source, scroll, width, height);
    }
}
