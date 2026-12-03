using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI.ViewManagement;

namespace Glisse.Demo.Pages;

public sealed partial class AccessibilityPage : UserControl
{
    private static readonly (string Keys, string Does)[] Shortcuts =
    [
        ("Tab, Shift+Tab", "Move between controls."),
        ("Arrow keys", "Move within a segmented control, a radio group, a tab bar, a select and the sidebar."),
        ("Space, Enter", "Press a button, flip a switch, tick a checkbox, open a select."),
        ("Home, End", "Jump to the ends of a slider, a segmented control, a tab bar or the sidebar."),
        ("Page Up, Page Down", "Move a slider ten steps."),
        ("Escape", "Close a menu, a dialog, a modal or a sheet, unless it says it cannot be dismissed."),
        ("Ctrl+B", "Fold and unfold the sidebar."),
    ];

    public AccessibilityPage()
    {
        InitializeComponent();

        Names.Xaml = """
            <!-- No text of its own: it borrows the label beside it. -->
            <glisse:Switch AutomationProperties.Name="Aeroplane mode" IsOn="True" />

            <glisse:Slider AutomationProperties.Name="Volume" Value="50" />

            <!-- An icon is not a name. -->
            <glisse:Button AutomationProperties.Name="Add a guest">
                <glisse:Button.Icon>
                    <FontIcon Glyph="&#xE710;" />
                </glisse:Button.Icon>
            </glisse:Button>

            <!-- Content is read out, so this one needs nothing more. -->
            <glisse:Checkbox Content="Its label is its name" />
            """;

        Describe();
        ListKeys();
    }

    /// <summary>
    /// Reads the same system settings the library reads. They are asked for
    /// here, not through Glisse, because answering them is the library's job
    /// and not part of its public surface.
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

        TransparencyTitle.Text = transparency ? "Transparency effects are on" : "Transparency effects are off";
        TransparencyText.Text = transparency
            ? "Glass frosts and tints what is behind it."
            : "Every glass surface falls back to an opaque fill of its own tint, so nothing shows through.";

        MotionTitle.Text = animations ? "Animation effects are on" : "Animation effects are off";
        MotionText.Text = animations
            ? "Presses stretch, thumbs spring to their place and overlays grow out of what opened them."
            : "Everything moves straight to its final state, with no spring and no sweep.";

        ContrastTitle.Text = highContrast ? "A contrast theme is on" : "No contrast theme is on";
        ContrastText.Text = highContrast
            ? "Glass is opaque, every rim is a definite edge, and the system's own colours are used throughout."
            : "Turn one on and glass becomes opaque, every rim becomes a definite edge, and the system's colours take over.";
    }

    private void ListKeys()
    {
        var code = (FontFamily)Application.Current.Resources["DemoCodeFontFamily"];
        var body = (Style)Application.Current.Resources["DemoExampleNoteStyle"];

        foreach (var (keys, does) in Shortcuts)
        {
            var row = new Grid { Padding = new Thickness(0, 10, 0, 10), ColumnSpacing = 20 };

            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var name = new TextBlock
            {
                Text = keys,
                FontFamily = code,
                FontSize = 12.5,
                VerticalAlignment = VerticalAlignment.Center,
            };

            var note = new TextBlock { Text = does, Style = body, VerticalAlignment = VerticalAlignment.Center };

            Grid.SetColumn(note, 1);
            row.Children.Add(name);
            row.Children.Add(note);

            Keys.Children.Add(row);
        }
    }
}
