using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class ButtonPage : UserControl
{
    private readonly bool _ready;
    private int _presses;

    public ButtonPage()
    {
        InitializeComponent();

        WithIcons.Xaml = """
            <glisse:Button Content="Share">
                <glisse:Button.Icon>
                    <FontIcon Glyph="&#xE72D;" />
                </glisse:Button.Icon>
            </glisse:Button>

            <glisse:Button Content="New message" Variant="Filled">
                <glisse:Button.Icon>
                    <FontIcon Glyph="&#xE70F;" />
                </glisse:Button.Icon>
            </glisse:Button>

            <!-- No label: a circle, and a name for Narrator. -->
            <glisse:Button AutomationProperties.Name="Add">
                <glisse:Button.Icon>
                    <FontIcon Glyph="&#xE710;" />
                </glisse:Button.Icon>
            </glisse:Button>

            <glisse:Button Content="Delete" Variant="Filled" IsDestructive="True">
                <glisse:Button.Icon>
                    <FontIcon Glyph="&#xE74D;" />
                </glisse:Button.Icon>
            </glisse:Button>
            """;

        Sizes.Xaml = """
            <glisse:Button Content="Small" Size="Small" />
            <glisse:Button Content="Medium" Size="Medium" />
            <glisse:Button Content="Large" Size="Large" />

            <glisse:Button Content="Accept" Variant="Filled" Tint="#FF34C759" />
            <glisse:Button Content="Snooze" Variant="Filled" Tint="#FFFF9500" />
            <glisse:Button Content="Upgrade" Variant="Filled" Tint="#FFAF52DE" />
            <glisse:Button Content="Learn more" Tint="#FF64D2FF" />
            """;

        _ready = true;
        Apply();
    }

    private void OnPicked(object? sender, string? value) => Apply();

    private void OnToggled(object? sender, bool on) => Apply();

    private void OnDemoClick(object sender, RoutedEventArgs args)
    {
        _presses++;
        Count.Text = _presses == 1 ? "Pressed once" : $"Pressed {_presses} times";
    }

    /// <summary>Puts the options onto the button, and into the markup shown under it.</summary>
    private void Apply()
    {
        if (!_ready)
        {
            return;
        }

        var filled = VariantPicker.Value == "Filled";
        var size = Enum.TryParse<GlisseSize>(SizePicker.Value, out var parsed) ? parsed : GlisseSize.Medium;

        Demo.Variant = filled ? Glisse.Controls.ButtonVariant.Filled : Glisse.Controls.ButtonVariant.Glass;
        Demo.Size = size;
        Demo.IsDestructive = DestructiveOption.IsOn;
        Demo.IsLoading = LoadingOption.IsOn;
        Demo.IsEnabled = !DisabledOption.IsOn;
        Demo.Icon = IconOption.IsOn ? new FontIcon { Glyph = "" } : null;

        var attributes = "Content=\"Continue\"";

        if (filled)
        {
            attributes += " Variant=\"Filled\"";
        }

        if (size != GlisseSize.Medium)
        {
            attributes += $" Size=\"{size}\"";
        }

        if (DestructiveOption.IsOn)
        {
            attributes += " IsDestructive=\"True\"";
        }

        if (LoadingOption.IsOn)
        {
            attributes += " IsLoading=\"True\"";
        }

        if (DisabledOption.IsOn)
        {
            attributes += " IsEnabled=\"False\"";
        }

        Basic.Xaml = IconOption.IsOn
            ? $"<glisse:Button {attributes} Click=\"OnContinue\">\n" +
              "    <glisse:Button.Icon>\n" +
              "        <FontIcon Glyph=\"&#xE72A;\" />\n" +
              "    </glisse:Button.Icon>\n" +
              "</glisse:Button>"
            : $"<glisse:Button {attributes} Click=\"OnContinue\" />";

        Basic.CSharp = """
            private void OnContinue(object sender, RoutedEventArgs args)
            {
                // A Glisse button is a ButtonBase: Click, Command and
                // CommandParameter all work as they do on any other button.
            }
            """;
    }
}
