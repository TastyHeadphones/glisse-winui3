using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class RadioGroupPage : UserControl
{
    private readonly bool _ready;

    public RadioGroupPage()
    {
        InitializeComponent();

        Basic.CSharp = """
            private void OnValueChanged(object? sender, string? value)
            {
                // "compact", "comfortable" or "spacious".
            }
            """;

        Partial.Xaml = """
            <glisse:RadioGroup Value="pro">
                <glisse:GlisseItem Label="Free" Value="free" />
                <glisse:GlisseItem Label="Pro" Value="pro" />
                <glisse:GlisseItem Label="Enterprise (ask us)" Value="enterprise" IsEnabled="False" />
            </glisse:RadioGroup>
            """;

        _ready = true;
        Apply();
    }

    private void OnValueChanged(object? sender, string? value)
    {
        if (_ready)
        {
            Readout.Text = $"Value: {value}";
        }
    }

    private void OnPicked(object? sender, string? value) => Apply();

    private void OnToggled(object? sender, bool on) => Apply();

    private void Apply()
    {
        if (!_ready)
        {
            return;
        }

        var horizontal = OrientationPicker.Value == "Horizontal";

        Demo.Orientation = horizontal ? Orientation.Horizontal : Orientation.Vertical;
        Demo.IsEnabled = !DisabledOption.IsOn;

        var extra = (horizontal ? "\n    Orientation=\"Horizontal\"" : string.Empty)
            + (DisabledOption.IsOn ? "\n    IsEnabled=\"False\"" : string.Empty);

        Basic.Xaml =
            "<glisse:RadioGroup\n" +
            "    Value=\"comfortable\"" + extra + "\n" +
            "    ValueChanged=\"OnValueChanged\">\n" +
            "    <glisse:GlisseItem Label=\"Compact\" Value=\"compact\" />\n" +
            "    <glisse:GlisseItem Label=\"Comfortable\" Value=\"comfortable\" />\n" +
            "    <glisse:GlisseItem Label=\"Spacious\" Value=\"spacious\" />\n" +
            "</glisse:RadioGroup>";
    }
}
