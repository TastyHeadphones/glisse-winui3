using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Glisse.Controls;

/// <summary>
/// Two buttons on one piece of glass that step a number down or up.
/// </summary>
/// <remarks>
/// The two halves share a single surface, with a hairline between them - they
/// are not two buttons side by side. That is why this is one control with a
/// template rather than a panel of <see cref="Button"/>s.
/// </remarks>
public partial class Stepper : Control
{
    private const string DecrementPartName = "PART_Decrement";
    private const string IncrementPartName = "PART_Increment";
    private const string MaterialPartName = "PART_Material";

    private Microsoft.UI.Xaml.Controls.Primitives.ButtonBase? _decrement;
    private Microsoft.UI.Xaml.Controls.Primitives.ButtonBase? _increment;
    private PressInteraction? _press;

    public Stepper()
    {
        DefaultStyleKey = typeof(Stepper);
        IsTabStop = true;
        Loaded += (_, _) => ApplyMetrics();
    }

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(double),
        typeof(Stepper),
        new PropertyMetadata(0d, OnValueChanged));

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
        nameof(Minimum),
        typeof(double),
        typeof(Stepper),
        new PropertyMetadata(double.NegativeInfinity, OnValueChanged));

    /// <summary>Unbounded by default, as in the web library.</summary>
    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
        nameof(Maximum),
        typeof(double),
        typeof(Stepper),
        new PropertyMetadata(double.PositiveInfinity, OnValueChanged));

    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public static readonly DependencyProperty StepProperty = DependencyProperty.Register(
        nameof(Step),
        typeof(double),
        typeof(Stepper),
        new PropertyMetadata(1d));

    public double Step
    {
        get => (double)GetValue(StepProperty);
        set => SetValue(StepProperty, value);
    }

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size),
        typeof(GlisseSize),
        typeof(Stepper),
        new PropertyMetadata(GlisseSize.Inherit, OnSizeChanged));

    /// <summary>28 / 32 / 40 px, or the enclosing <see cref="Modal"/>'s size.</summary>
    public GlisseSize Size
    {
        get => (GlisseSize)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>Raised after <see cref="Value"/> changes.</summary>
    public event EventHandler<double>? ValueChanged;

    private static void OnValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var stepper = (Stepper)sender;
        var coerced = Math.Clamp(stepper.Value, stepper.Minimum, stepper.Maximum);

        if (Math.Abs(coerced - stepper.Value) > double.Epsilon)
        {
            stepper.Value = coerced;
            return;
        }

        stepper.UpdateButtons();

        if (args.Property == ValueProperty)
        {
            stepper.ValueChanged?.Invoke(stepper, coerced);
        }
    }

    private static void OnSizeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((Stepper)sender).ApplyMetrics();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_decrement is not null)
        {
            _decrement.Click -= OnDecrementClick;
        }

        if (_increment is not null)
        {
            _increment.Click -= OnIncrementClick;
        }

        _decrement = GetTemplateChild(DecrementPartName) as Microsoft.UI.Xaml.Controls.Primitives.ButtonBase;
        _increment = GetTemplateChild(IncrementPartName) as Microsoft.UI.Xaml.Controls.Primitives.ButtonBase;

        if (_decrement is not null)
        {
            _decrement.Click += OnDecrementClick;
        }

        if (_increment is not null)
        {
            _increment.Click += OnIncrementClick;
        }

        _press?.Dispose();
        _press = new PressInteraction(this, GetTemplateChild(MaterialPartName) as GlassLayer)
        {
            Stretch = ThemeTokens.PressStretch(this),
        };

        ApplyMetrics();
        UpdateButtons();
    }

    private void ApplyMetrics()
    {
        var metrics = SizeMetrics.Resolve(this, Size);
        Height = metrics.Height;
        MinHeight = metrics.Height;
        CornerRadius = metrics.CornerRadius;
        FontSize = metrics.FontSize;

        // Two square halves, so the control is twice as wide as it is tall.
        Width = metrics.Height * 2d;
    }

    /// <summary>
    /// Greys the half that cannot move any further. The web library relies on a
    /// native input's own clamping; here the buttons say so themselves.
    /// </summary>
    private void UpdateButtons()
    {
        if (_decrement is not null)
        {
            _decrement.IsEnabled = IsEnabled && Value - Step >= Minimum;
        }

        if (_increment is not null)
        {
            _increment.IsEnabled = IsEnabled && Value + Step <= Maximum;
        }
    }

    private void OnDecrementClick(object sender, RoutedEventArgs args)
    {
        Value = Math.Clamp(Value - Step, Minimum, Maximum);
    }

    private void OnIncrementClick(object sender, RoutedEventArgs args)
    {
        Value = Math.Clamp(Value + Step, Minimum, Maximum);
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (!IsEnabled)
        {
            return;
        }

        switch (e.Key)
        {
            case VirtualKey.Down or VirtualKey.Left or VirtualKey.Subtract:
                Value = Math.Clamp(Value - Step, Minimum, Maximum);
                e.Handled = true;
                break;
            case VirtualKey.Up or VirtualKey.Right or VirtualKey.Add:
                Value = Math.Clamp(Value + Step, Minimum, Maximum);
                e.Handled = true;
                break;
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new StepperAutomationPeer(this);
    }

    private sealed partial class StepperAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider
    {
        private readonly Stepper _owner;

        internal StepperAutomationPeer(Stepper owner)
            : base(owner)
        {
            _owner = owner;
        }

        public bool IsReadOnly => !_owner.IsEnabled;

        public double LargeChange => _owner.Step;

        public double Maximum => _owner.Maximum;

        public double Minimum => _owner.Minimum;

        public double SmallChange => _owner.Step;

        public double Value => _owner.Value;

        public void SetValue(double value)
        {
            _owner.Value = Math.Clamp(value, _owner.Minimum, _owner.Maximum);
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Spinner;
        }

        protected override object GetPatternCore(PatternInterface patternInterface)
        {
            return patternInterface == PatternInterface.RangeValue ? this : base.GetPatternCore(patternInterface);
        }
    }
}
