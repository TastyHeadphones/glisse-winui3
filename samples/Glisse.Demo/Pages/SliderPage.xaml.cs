using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class SliderPage : UserControl
{
    private readonly bool _ready;

    public SliderPage()
    {
        InitializeComponent();

        Basic.CSharp = """
            private void OnValueChanged(object? sender, double value)
            {
                // Raised as the knob moves, already snapped to the step.
            }
            """;

        Ranges.Xaml = """
            <!-- 0 to 1, in hundredths. -->
            <glisse:Slider Maximum="1" Step="0.01" Value="0.6" />

            <!-- 16 to 28, in halves. -->
            <glisse:Slider Minimum="16" Maximum="28" Step="0.5" Value="20.5" />
            """;

        _ready = true;
        Apply();
    }

    private void OnValueChanged(object? sender, double value)
    {
        if (_ready)
        {
            Readout.Text = $"Value: {value:0.##}";
        }
    }

    private void OnTemperatureChanged(object? sender, double value)
    {
        if (_ready)
        {
            Temperature.Text = $"Temperature: {value:0.0} degrees";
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

        var step = double.TryParse(StepPicker.Value, out var parsed) ? parsed : 1d;

        Demo.Step = step;
        Demo.IsEnabled = !DisabledOption.IsOn;

        Basic.Xaml =
            "<glisse:Slider\n" +
            "    Minimum=\"0\"\n" +
            "    Maximum=\"100\"\n" +
            $"    Step=\"{step:0}\"\n" +
            "    Value=\"40\"" +
            (DisabledOption.IsOn ? "\n    IsEnabled=\"False\"" : string.Empty) + "\n" +
            "    ValueChanged=\"OnValueChanged\" />";
    }
}
