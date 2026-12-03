using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class StepperPage : UserControl
{
    private readonly bool _ready;

    public StepperPage()
    {
        InitializeComponent();

        Basic.CSharp = """
            private void OnValueChanged(object? sender, double value)
            {
                // Clamped to Minimum and Maximum before it gets here.
            }
            """;

        Limits.Xaml = """
            <glisse:Stepper Minimum="0" Maximum="5" Value="0" />
            <glisse:Stepper Minimum="0" Maximum="5" Value="5" />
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

    private void OnPicked(object? sender, string? value) => Apply();

    private void OnToggled(object? sender, bool on) => Apply();

    private void Apply()
    {
        if (!_ready)
        {
            return;
        }

        var size = Enum.TryParse<GlisseSize>(SizePicker.Value, out var parsed) ? parsed : GlisseSize.Medium;
        var step = double.TryParse(StepPicker.Value, out var number) ? number : 1d;

        Demo.Size = size;
        Demo.Step = step;
        Demo.IsEnabled = !DisabledOption.IsOn;

        Basic.Xaml =
            "<glisse:Stepper\n" +
            "    Minimum=\"0\"\n" +
            "    Maximum=\"10\"\n" +
            $"    Step=\"{step:0}\"\n" +
            "    Value=\"2\"" +
            (size != GlisseSize.Medium ? $"\n    Size=\"{size}\"" : string.Empty) +
            (DisabledOption.IsOn ? "\n    IsEnabled=\"False\"" : string.Empty) + "\n" +
            "    ValueChanged=\"OnValueChanged\" />";
    }
}
