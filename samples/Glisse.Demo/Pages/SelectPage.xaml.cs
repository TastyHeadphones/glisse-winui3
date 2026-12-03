using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class SelectPage : UserControl
{
    private readonly bool _ready;

    public SelectPage()
    {
        InitializeComponent();

        Basic.CSharp = """
            private void OnValueChanged(object? sender, string? value)
            {
                // The chosen item's Value.
            }
            """;

        Partial.Xaml = """
            <glisse:Select Value="png">
                <glisse:GlisseItem Label="PNG" Value="png" />
                <glisse:GlisseItem Label="JPEG" Value="jpeg" />
                <glisse:GlisseItem Label="PDF (not on this plan)" Value="pdf" IsEnabled="False" />
            </glisse:Select>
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

        var size = Enum.TryParse<GlisseSize>(SizePicker.Value, out var parsed) ? parsed : GlisseSize.Medium;

        Demo.Size = size;
        Demo.IsEnabled = !DisabledOption.IsOn;

        Basic.Xaml =
            "<glisse:Select\n" +
            "    Value=\"cet\"" +
            (size != GlisseSize.Medium ? $"\n    Size=\"{size}\"" : string.Empty) +
            (DisabledOption.IsOn ? "\n    IsEnabled=\"False\"" : string.Empty) + "\n" +
            "    ValueChanged=\"OnValueChanged\">\n" +
            "    <glisse:GlisseItem Label=\"London\" Value=\"gmt\" />\n" +
            "    <glisse:GlisseItem Label=\"Paris\" Value=\"cet\" />\n" +
            "    <glisse:GlisseItem Label=\"New York\" Value=\"est\" />\n" +
            "    <glisse:GlisseItem Label=\"Tokyo\" Value=\"jst\" />\n" +
            "    <glisse:GlisseItem Label=\"Sydney\" Value=\"aest\" />\n" +
            "</glisse:Select>";
    }
}
