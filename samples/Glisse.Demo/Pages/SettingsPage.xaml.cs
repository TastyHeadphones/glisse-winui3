using Glisse.Demo.Shell;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Glisse.Demo.Pages;

public sealed partial class SettingsPage : UserControl
{
    private readonly Dictionary<Scene, Button> _swatches = [];
    private readonly bool _ready;

    public SettingsPage()
    {
        InitializeComponent();

        ThemePicker.Value = AppSettings.Theme.ToString();

        foreach (var scene in Scenes.All)
        {
            var swatch = new Button
            {
                Style = (Style)Application.Current.Resources["DemoSwatchButtonStyle"],
                Width = 30,
                Height = 30,
                Background = Scenes.Swatch(scene),
            };

            AutomationProperties.SetName(swatch, $"{Scenes.Name(scene)} backdrop");
            ToolTipService.SetToolTip(swatch, Scenes.Name(scene));

            swatch.Click += (_, _) =>
            {
                AppSettings.Scene = scene;
                MarkScene();
            };

            _swatches[scene] = swatch;
            ScenePicker.Children.Add(swatch);
        }

        MarkScene();

        var version = typeof(Glisse.Controls.Glass).Assembly.GetName().Version;
        VersionText.Text = version is null
            ? "Windows App SDK 1.6"
            : $"Version {version.Major}.{version.Minor}.{version.Build}, on Windows App SDK 1.6";

        // The theme button in the bar can change the theme while this page
        // is showing.
        Loaded += (_, _) => AppSettings.ThemeChanged += OnThemeChanged;
        Unloaded += (_, _) => AppSettings.ThemeChanged -= OnThemeChanged;

        _ready = true;
    }

    private void OnThemeChanged(object? sender, EventArgs args)
    {
        ThemePicker.Value = AppSettings.Theme.ToString();
    }

    private void OnThemePicked(object? sender, string? value)
    {
        if (_ready && Enum.TryParse<ElementTheme>(value, out var theme))
        {
            AppSettings.Theme = theme;
        }
    }

    private void MarkScene()
    {
        foreach (var (scene, swatch) in _swatches)
        {
            swatch.BorderThickness = new Thickness(scene == AppSettings.Scene ? 2.5 : 0);
            swatch.BorderBrush = (Brush)Application.Current.Resources["GlisseFillBrush"];
        }

        SceneNote.Text = $"{Scenes.Name(AppSettings.Scene)}. The picture every stage opens on; "
            + "the swatches in the corner of a stage change that one stage.";
    }

    private async void OnOpenRepository(object sender, RoutedEventArgs args)
    {
        await Windows.System.Launcher.LaunchUriAsync(new Uri(Catalog.Repository));
    }

    private async void OnOpenOriginal(object sender, RoutedEventArgs args)
    {
        await Windows.System.Launcher.LaunchUriAsync(new Uri(Catalog.Original));
    }
}
