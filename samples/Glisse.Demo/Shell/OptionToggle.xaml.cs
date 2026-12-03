using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Shell;

/// <summary>A switch with its name beside it, for an example's options pane.</summary>
public sealed partial class OptionToggle : UserControl
{
    public OptionToggle()
    {
        InitializeComponent();

        Toggle.Toggled += (_, on) =>
        {
            if (IsOn != on)
            {
                IsOn = on;
            }

            Toggled?.Invoke(this, on);
        };
    }

    /// <summary>Raised after the switch changes, with its new state.</summary>
    public event EventHandler<bool>? Toggled;

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label),
        typeof(string),
        typeof(OptionToggle),
        new PropertyMetadata(string.Empty, OnLabelChanged));

    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public static readonly DependencyProperty IsOnProperty = DependencyProperty.Register(
        nameof(IsOn),
        typeof(bool),
        typeof(OptionToggle),
        new PropertyMetadata(false, (sender, args) => ((OptionToggle)sender).Toggle.IsOn = (bool)args.NewValue));

    public bool IsOn
    {
        get => (bool)GetValue(IsOnProperty);
        set => SetValue(IsOnProperty, value);
    }

    private static void OnLabelChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var option = (OptionToggle)sender;
        option.LabelText.Text = (string)args.NewValue;

        // The switch has no label of its own to read out, so it borrows this.
        AutomationProperties.SetName(option.Toggle, (string)args.NewValue);
    }
}
