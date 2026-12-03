using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class ProgressPage : UserControl
{
    private readonly bool _ready;
    private DispatcherTimer? _timer;
    private int _ticks;

    public ProgressPage()
    {
        InitializeComponent();

        Export.Xaml = """
            <glisse:Progress x:Name="Bar" Value="0" />
            <glisse:Button Content="Export" Variant="Filled" Click="OnStart" />
            """;

        Export.CSharp = """
            // NaN is "no value": the bar sweeps.
            Bar.Value = double.NaN;

            // Then a fraction of Maximum, as soon as there is one.
            Bar.Value = written / (double)total;
            """;

        Unloaded += (_, _) => _timer?.Stop();

        _ready = true;
        Apply();
    }

    private void OnSlid(object? sender, double value) => Apply();

    private void OnToggled(object? sender, bool on) => Apply();

    private void Apply()
    {
        if (!_ready)
        {
            return;
        }

        var fraction = Math.Round(ValueSlider.Value) / 100d;
        var indeterminate = IndeterminateOption.IsOn;

        Demo.Value = indeterminate ? double.NaN : fraction;
        ValueSlider.IsEnabled = !indeterminate;
        Readout.Text = indeterminate ? "Indeterminate" : $"{fraction:P0}";

        Basic.Xaml = indeterminate
            ? "<glisse:Progress />"
            : $"<glisse:Progress Value=\"{fraction:0.##}\" />";
    }

    /// <summary>A pretend export: a pause with nothing to measure, then a count.</summary>
    private void OnStart(object sender, RoutedEventArgs args)
    {
        _timer?.Stop();
        _ticks = 0;

        TaskButton.IsLoading = true;
        TaskBar.Value = double.NaN;
        TaskLabel.Text = "Preparing";

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) };

        _timer.Tick += (_, _) =>
        {
            _ticks++;

            // The first second and a half is "preparing".
            if (_ticks < 25)
            {
                return;
            }

            var fraction = Math.Min(1d, (_ticks - 25) / 60d);

            TaskBar.Value = fraction;
            TaskLabel.Text = $"Exporting {fraction:P0}";

            if (fraction >= 1d)
            {
                _timer?.Stop();
                TaskButton.IsLoading = false;
                TaskLabel.Text = "Exported";
            }
        };

        _timer.Start();
    }
}
