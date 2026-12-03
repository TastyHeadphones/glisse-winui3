using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class SwitchPage : UserControl
{
    private readonly bool _ready;

    public SwitchPage()
    {
        InitializeComponent();

        Basic.Xaml = """
            <glisse:Switch IsOn="True" Toggled="OnSwitched" />
            """;

        Basic.CSharp = """
            private void OnSwitched(object? sender, bool isOn)
            {
                // Raised when the user flips it and when IsOn is set in code.
            }
            """;

        Rows.Xaml = """
            <Grid>
                <TextBlock Text="Wi-Fi" VerticalAlignment="Center" />
                <glisse:Switch
                    HorizontalAlignment="Right"
                    AutomationProperties.Name="Wi-Fi"
                    IsOn="True" />
            </Grid>

            <Grid>
                <TextBlock Text="Aeroplane mode" VerticalAlignment="Center" />
                <glisse:Switch
                    HorizontalAlignment="Right"
                    AutomationProperties.Name="Aeroplane mode"
                    IsEnabled="False" />
            </Grid>
            """;

        _ready = true;
    }

    private void OnSwitched(object? sender, bool isOn)
    {
        if (_ready)
        {
            Readout.Text = $"IsOn: {isOn}";
        }
    }

    private void OnToggled(object? sender, bool on)
    {
        if (_ready)
        {
            Demo.IsEnabled = !DisabledOption.IsOn;
        }
    }
}
