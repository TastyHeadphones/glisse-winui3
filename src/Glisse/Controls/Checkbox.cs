using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Glisse.Controls;

/// <summary>
/// A macOS checkbox: a small rounded square that fills with the accent colour
/// and draws a check.
/// </summary>
/// <remarks>
/// <see cref="IsIndeterminate"/> is the state for "some of what it stands for
/// is on", and draws a dash instead of a check. Clicking an indeterminate
/// checkbox turns it on, matching the web library's own input.
/// </remarks>
public partial class Checkbox : Control
{
    public Checkbox()
    {
        DefaultStyleKey = typeof(Checkbox);
        IsTabStop = true;
    }

    public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(
        nameof(IsChecked),
        typeof(bool),
        typeof(Checkbox),
        new PropertyMetadata(false, OnStateChanged));

    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    public static readonly DependencyProperty IsIndeterminateProperty = DependencyProperty.Register(
        nameof(IsIndeterminate),
        typeof(bool),
        typeof(Checkbox),
        new PropertyMetadata(false, OnStateChanged));

    /// <summary>Some of what it stands for is on.</summary>
    public bool IsIndeterminate
    {
        get => (bool)GetValue(IsIndeterminateProperty);
        set => SetValue(IsIndeterminateProperty, value);
    }

    public static readonly DependencyProperty ContentProperty = DependencyProperty.Register(
        nameof(Content),
        typeof(object),
        typeof(Checkbox),
        new PropertyMetadata(null));

    /// <summary>
    /// The label beside the box. The web library puts the input inside a
    /// <c>label</c>; here the label is part of the control, so the whole row is
    /// the hit target.
    /// </summary>
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>Raised after the checked state changes.</summary>
    public event EventHandler<bool>? CheckedChanged;

    private static void OnStateChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var checkbox = (Checkbox)sender;

        // Checked and indeterminate are mutually exclusive: setting one clears
        // the other, so no template has to cope with both at once.
        if (args.Property == IsCheckedProperty && checkbox.IsChecked && checkbox.IsIndeterminate)
        {
            checkbox.IsIndeterminate = false;
            return;
        }

        if (args.Property == IsIndeterminateProperty && checkbox.IsIndeterminate && checkbox.IsChecked)
        {
            checkbox.IsChecked = false;
            return;
        }

        checkbox.UpdateStates();

        if (args.Property == IsCheckedProperty)
        {
            checkbox.CheckedChanged?.Invoke(checkbox, checkbox.IsChecked);
        }
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateStates();
    }

    private void UpdateStates()
    {
        var state = IsIndeterminate ? "Indeterminate" : IsChecked ? "Checked" : "Unchecked";
        VisualStateManager.GoToState(this, state, true);
        VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", true);
    }

    private void Activate()
    {
        if (!IsEnabled)
        {
            return;
        }

        if (IsIndeterminate)
        {
            IsIndeterminate = false;
            IsChecked = true;
            return;
        }

        IsChecked = !IsChecked;
    }

    protected override void OnPointerReleased(PointerRoutedEventArgs e)
    {
        base.OnPointerReleased(e);
        Activate();
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Key is VirtualKey.Space or VirtualKey.Enter)
        {
            Activate();
            e.Handled = true;
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new CheckboxAutomationPeer(this);
    }

    private sealed partial class CheckboxAutomationPeer : FrameworkElementAutomationPeer, IToggleProvider
    {
        private readonly Checkbox _owner;

        internal CheckboxAutomationPeer(Checkbox owner)
            : base(owner)
        {
            _owner = owner;
        }

        public ToggleState ToggleState => _owner switch
        {
            { IsIndeterminate: true } => ToggleState.Indeterminate,
            { IsChecked: true } => ToggleState.On,
            _ => ToggleState.Off,
        };

        public void Toggle()
        {
            _owner.Activate();
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.CheckBox;
        }

        protected override string GetNameCore()
        {
            var name = base.GetNameCore();
            return string.IsNullOrEmpty(name) ? _owner.Content as string ?? string.Empty : name;
        }

        protected override object GetPatternCore(PatternInterface patternInterface)
        {
            return patternInterface == PatternInterface.Toggle ? this : base.GetPatternCore(patternInterface);
        }
    }
}
