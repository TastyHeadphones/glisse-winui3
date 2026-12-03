using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace Glisse.Demo.Pages;

public sealed partial class ThemingPage : UserControl
{
    private static readonly (string Key, string What)[] Worth =
    [
        ("GlisseFillBrush", "The accent: a filled button, a slider's fill, a checked box."),
        ("GlisseOnBrush", "A switch that is on."),
        ("GlisseDestructiveBrush", "Anything marked destructive."),
        ("GlisseGlassColor", "The tint of a control's glass. Its alpha is the glass's density."),
        ("GlisseGlassRegularColor", "The denser tint of a panel: a menu, a dialog, a sheet."),
        ("GlisseBlur", "How far glass frosts what is behind it, in px."),
        ("GlisseGlassSaturation", "How much glass lifts the colour of what is behind it."),
        ("GlisseForegroundBrush", "Text and icons on glass."),
        ("GlisseControlHeightMedium", "32 px. Small is 28 and large is 40."),
        ("GlisseSidebarWidth", "240 px. The rail is GlisseSidebarWidthIcon, 50 px."),
        ("GlisseFontFamily", "The text face. SF Pro where it is installed, then Segoe UI Variable."),
    ];

    public ThemingPage()
    {
        InitializeComponent();

        Local.Xaml = """
            <StackPanel>
                <StackPanel.Resources>
                    <SolidColorBrush x:Key="GlisseFillBrush" Color="#FFFF2D55" />
                    <SolidColorBrush x:Key="GlisseOnBrush" Color="#FFFF2D55" />
                </StackPanel.Resources>

                <glisse:Switch IsOn="True" />
                <glisse:Slider Value="60" />
                <glisse:Checkbox Content="A checkbox" IsChecked="True" />
                <glisse:Button Content="Continue" Variant="Filled" />
            </StackPanel>

            <!-- For the whole app, do the same in App.xaml, in each theme:

            <ResourceDictionary.ThemeDictionaries>
                <ResourceDictionary x:Key="Light">
                    <SolidColorBrush x:Key="GlisseFillBrush" Color="#FFFF2D55" />
                </ResourceDictionary>
                <ResourceDictionary x:Key="Dark">
                    <SolidColorBrush x:Key="GlisseFillBrush" Color="#FFFF375F" />
                </ResourceDictionary>
            </ResourceDictionary.ThemeDictionaries>
            -->
            """;

        Themes.Xaml = """
            <Border RequestedTheme="Light" Background="#FFF2F2F7" CornerRadius="24" Padding="20">
                <StackPanel Spacing="16">
                    <glisse:SegmentedControl Value="one"> ... </glisse:SegmentedControl>
                    <glisse:Slider Value="45" />
                    <glisse:Button Content="Filled" Variant="Filled" />
                </StackPanel>
            </Border>

            <Border RequestedTheme="Dark" Background="#FF151517" CornerRadius="24" Padding="20">
                <!-- the same controls -->
            </Border>
            """;

        var code = (FontFamily)Application.Current.Resources["DemoCodeFontFamily"];
        var body = (Style)Application.Current.Resources["DemoExampleNoteStyle"];

        foreach (var (key, what) in Worth)
        {
            var row = new Grid { Padding = new Thickness(0, 10, 0, 10), ColumnSpacing = 20 };

            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(230) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var name = new TextBlock
            {
                Text = key,
                FontFamily = code,
                FontSize = 12.5,
                IsTextSelectionEnabled = true,
                VerticalAlignment = VerticalAlignment.Center,
            };

            var note = new TextBlock { Text = what, Style = body, VerticalAlignment = VerticalAlignment.Center };

            Grid.SetColumn(note, 1);
            row.Children.Add(name);
            row.Children.Add(note);

            Tokens.Children.Add(row);
        }
    }
}
