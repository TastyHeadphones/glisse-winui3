using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class SegmentedControlPage : UserControl
{
    private readonly bool _ready;

    public SegmentedControlPage()
    {
        InitializeComponent();

        Basic.CSharp = """
            private void OnValueChanged(object? sender, string? value)
            {
                // "day", "week", "month" or "year".
            }
            """;

        More.Xaml = """
            <glisse:SegmentedControl Value="metric">
                <glisse:GlisseItem Label="Metric" Value="metric" />
                <glisse:GlisseItem Label="Imperial" Value="imperial" />
            </glisse:SegmentedControl>

            <glisse:SegmentedControl Value="high">
                <glisse:GlisseItem Label="Low" Value="low" />
                <glisse:GlisseItem Label="High" Value="high" />
                <glisse:GlisseItem Label="Lossless" Value="lossless" IsEnabled="False" />
            </glisse:SegmentedControl>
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
            "<glisse:SegmentedControl\n" +
            "    Value=\"week\"" +
            (size != GlisseSize.Medium ? $"\n    Size=\"{size}\"" : string.Empty) +
            (DisabledOption.IsOn ? "\n    IsEnabled=\"False\"" : string.Empty) + "\n" +
            "    ValueChanged=\"OnValueChanged\">\n" +
            "    <glisse:GlisseItem Label=\"Day\" Value=\"day\" />\n" +
            "    <glisse:GlisseItem Label=\"Week\" Value=\"week\" />\n" +
            "    <glisse:GlisseItem Label=\"Month\" Value=\"month\" />\n" +
            "    <glisse:GlisseItem Label=\"Year\" Value=\"year\" />\n" +
            "</glisse:SegmentedControl>";
    }
}
