using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class CheckboxPage : UserControl
{
    private readonly bool _ready;
    private bool _settingAll;

    public CheckboxPage()
    {
        InitializeComponent();

        Basic.Xaml = """
            <glisse:Checkbox
                Content="Send me the weekly digest"
                IsChecked="True"
                CheckedChanged="OnChecked" />
            """;

        Basic.CSharp = """
            private void OnChecked(object? sender, bool isChecked)
            {
                // The event carries the new state.
            }
            """;

        Group.Xaml = """
            <glisse:Checkbox x:Name="All" Content="All notifications" CheckedChanged="OnAllChecked" />

            <StackPanel Margin="30,0,0,0" Spacing="12">
                <glisse:Checkbox x:Name="Mentions" Content="Mentions" IsChecked="True" CheckedChanged="OnOneChecked" />
                <glisse:Checkbox x:Name="Replies" Content="Replies" IsChecked="True" CheckedChanged="OnOneChecked" />
                <glisse:Checkbox x:Name="Digests" Content="Weekly digest" CheckedChanged="OnOneChecked" />
            </StackPanel>
            """;

        Group.CSharp = """
            private void OnOneChecked(object? sender, bool isChecked)
            {
                var boxes = new[] { Mentions, Replies, Digests };
                var on = boxes.Count(box => box.IsChecked);

                All.IsChecked = on == boxes.Length;
                All.IsIndeterminate = on > 0 && on < boxes.Length;
            }

            private void OnAllChecked(object? sender, bool isChecked)
            {
                foreach (var box in new[] { Mentions, Replies, Digests })
                {
                    box.IsChecked = isChecked;
                }
            }
            """;

        _ready = true;
        Summarise();
    }

    private void OnChecked(object? sender, bool isChecked)
    {
        if (_ready)
        {
            Readout.Text = $"IsChecked: {isChecked}";
        }
    }

    private void OnToggled(object? sender, bool on)
    {
        if (!_ready)
        {
            return;
        }

        Demo.IsIndeterminate = IndeterminateOption.IsOn;
        Demo.IsEnabled = !DisabledOption.IsOn;
    }

    private void OnOneChecked(object? sender, bool isChecked)
    {
        if (_ready && !_settingAll)
        {
            Summarise();
        }
    }

    private void OnAllChecked(object? sender, bool isChecked)
    {
        if (!_ready || _settingAll)
        {
            return;
        }

        _settingAll = true;

        foreach (var box in new[] { Mentions, Replies, Digests })
        {
            box.IsChecked = isChecked;
        }

        All.IsIndeterminate = false;
        _settingAll = false;
    }

    /// <summary>All on, all off, or some of each.</summary>
    private void Summarise()
    {
        var boxes = new[] { Mentions, Replies, Digests };
        var on = boxes.Count(box => box.IsChecked);

        _settingAll = true;
        All.IsChecked = on == boxes.Length;
        All.IsIndeterminate = on > 0 && on < boxes.Length;
        _settingAll = false;
    }
}
