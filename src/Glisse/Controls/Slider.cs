using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Glisse.Controls;

/// <summary>
/// A value on a track. Held, the thumb becomes a lens that magnifies the track.
/// </summary>
public partial class Slider : Control
{
    private const string TrackPartName = "PART_Track";
    private const string FillPartName = "PART_Fill";
    private const string ThumbPartName = "PART_Thumb";
    private const string ThumbMaterialPartName = "PART_ThumbMaterial";

    /// <summary>The thumb is a capsule: css:lg-slider-thumb, 60 x 40 at 0.6.</summary>
    private const double ThumbWidth = 36;
    private const double ThumbHeight = 24;

    private FrameworkElement? _track;
    private FrameworkElement? _fill;
    private FrameworkElement? _thumb;
    private GlassLayer? _thumbMaterial;
    private bool _dragging;

    public Slider()
    {
        DefaultStyleKey = typeof(Slider);
        IsTabStop = true;
        SizeChanged += (_, _) => Reposition(animate: false);
        IsEnabledChanged += (_, _) =>
            VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", true);
    }

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(double),
        typeof(Slider),
        new PropertyMetadata(0d, OnValueChanged));

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
        nameof(Minimum),
        typeof(double),
        typeof(Slider),
        new PropertyMetadata(0d, OnRangeChanged));

    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
        nameof(Maximum),
        typeof(double),
        typeof(Slider),
        new PropertyMetadata(100d, OnRangeChanged));

    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public static readonly DependencyProperty StepProperty = DependencyProperty.Register(
        nameof(Step),
        typeof(double),
        typeof(Slider),
        new PropertyMetadata(1d));

    /// <summary>How far one keypress, or one notch of a drag, moves the value.</summary>
    public double Step
    {
        get => (double)GetValue(StepProperty);
        set => SetValue(StepProperty, value);
    }

    /// <summary>Raised after <see cref="Value"/> changes.</summary>
    public event EventHandler<double>? ValueChanged;

    private static void OnValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var slider = (Slider)sender;
        var coerced = slider.Coerce((double)args.NewValue);

        if (Math.Abs(coerced - (double)args.NewValue) > double.Epsilon)
        {
            slider.Value = coerced;
            return;
        }

        slider.Reposition(animate: !slider._dragging);
        slider.ValueChanged?.Invoke(slider, coerced);
    }

    private static void OnRangeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var slider = (Slider)sender;
        slider.Value = slider.Coerce(slider.Value);
        slider.Reposition(animate: false);
    }

    /// <summary>
    /// Clamps to the range and snaps to the nearest step, measured from
    /// <see cref="Minimum"/> so a non-zero minimum still lands on whole steps.
    /// </summary>
    private double Coerce(double value)
    {
        var min = Math.Min(Minimum, Maximum);
        var max = Math.Max(Minimum, Maximum);
        var clamped = Math.Clamp(value, min, max);

        if (Step <= 0)
        {
            return clamped;
        }

        var steps = Math.Round((clamped - min) / Step, MidpointRounding.AwayFromZero);
        return Math.Clamp(min + (steps * Step), min, max);
    }

    /// <summary>Where the value sits on the track, 0 to 1.</summary>
    private double Fraction
    {
        get
        {
            var span = Maximum - Minimum;
            return Math.Abs(span) < double.Epsilon ? 0d : Math.Clamp((Value - Minimum) / span, 0d, 1d);
        }
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _track = GetTemplateChild(TrackPartName) as FrameworkElement;
        _fill = GetTemplateChild(FillPartName) as FrameworkElement;
        _thumb = GetTemplateChild(ThumbPartName) as FrameworkElement;
        _thumbMaterial = GetTemplateChild(ThumbMaterialPartName) as GlassLayer;

        if (_thumb is not null)
        {
            _thumb.Width = ThumbWidth;
            _thumb.Height = ThumbHeight;
            ElementCompositionPreview.SetIsTranslationEnabled(_thumb, true);
        }

        VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", false);
        Reposition(animate: false);
    }

    private double Travel => Math.Max(0d, (_track?.ActualWidth ?? 0d) - ThumbWidth);

    private void Reposition(bool animate)
    {
        if (_thumb is null)
        {
            return;
        }

        var offset = (float)(Travel * Fraction);

        if (_fill is not null)
        {
            // The fill stops at the thumb's centre, not its leading edge, so
            // the filled portion reads as the value rather than the value plus
            // half a thumb.
            _fill.Width = offset + (ThumbWidth / 2d);
        }

        var visual = ElementCompositionPreview.GetElementVisual(_thumb);
        var target = new Vector3(offset, 0f, 0f);

        if (!animate || !SystemPreferences.AnimationsEnabled)
        {
            visual.Properties.InsertVector3("Translation", target);
            return;
        }

        visual.StartAnimation(
            "Translation",
            Springs.Vector3(visual.Compositor, target, Springs.TravelDamping, Springs.TravelPeriod));
    }

    /// <summary>While held, the thumb lifts into a deeper lens.</summary>
    private void SetHeld(bool held)
    {
        if (_thumb is null)
        {
            return;
        }

        var visual = ElementCompositionPreview.GetElementVisual(_thumb);
        visual.CenterPoint = new Vector3((float)(ThumbWidth / 2), (float)(ThumbHeight / 2), 0f);

        var scale = held ? new Vector3(1.18f, 1.18f, 1f) : Vector3.One;

        if (SystemPreferences.AnimationsEnabled)
        {
            visual.StartAnimation(
                "Scale",
                Springs.Vector3(visual.Compositor, scale, Springs.PressDamping, Springs.PressPeriod));
        }
        else
        {
            visual.Scale = scale;
        }

        if (_thumbMaterial is not null)
        {
            // A white knob at rest, a bead of clear glass while it is being
            // dragged, with the rail and its fill showing through.
            _thumbMaterial.Tint = ThemeTokens.Color(
                this,
                held ? "GlisseKnobHeldColor" : "GlisseKnobColor",
                Microsoft.UI.Colors.White);
        }
    }

    private void SetValueFromPointer(PointerRoutedEventArgs args)
    {
        if (_track is null || Travel <= 0)
        {
            return;
        }

        var x = args.GetCurrentPoint(_track).Position.X - (ThumbWidth / 2d);
        var fraction = Math.Clamp(x / Travel, 0d, 1d);
        Value = Coerce(Minimum + (fraction * (Maximum - Minimum)));
    }

    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (!IsEnabled)
        {
            return;
        }

        _dragging = true;
        CapturePointer(e.Pointer);
        SetHeld(true);
        SetValueFromPointer(e);
        Focus(FocusState.Pointer);
    }

    protected override void OnPointerMoved(PointerRoutedEventArgs e)
    {
        base.OnPointerMoved(e);

        if (_dragging)
        {
            SetValueFromPointer(e);
        }
    }

    protected override void OnPointerReleased(PointerRoutedEventArgs e)
    {
        base.OnPointerReleased(e);
        _dragging = false;
        ReleasePointerCapture(e.Pointer);
        SetHeld(false);
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _dragging = false;
        SetHeld(false);
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (!IsEnabled)
        {
            return;
        }

        var step = Step <= 0 ? (Maximum - Minimum) / 100d : Step;

        switch (e.Key)
        {
            case VirtualKey.Left or VirtualKey.Down:
                Value = Coerce(Value - step);
                e.Handled = true;
                break;
            case VirtualKey.Right or VirtualKey.Up:
                Value = Coerce(Value + step);
                e.Handled = true;
                break;
            case VirtualKey.Home:
                Value = Coerce(Minimum);
                e.Handled = true;
                break;
            case VirtualKey.End:
                Value = Coerce(Maximum);
                e.Handled = true;
                break;
            case VirtualKey.PageDown:
                Value = Coerce(Value - (step * 10));
                e.Handled = true;
                break;
            case VirtualKey.PageUp:
                Value = Coerce(Value + (step * 10));
                e.Handled = true;
                break;
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SliderAutomationPeer(this);
    }

    private sealed partial class SliderAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider
    {
        private readonly Slider _owner;

        internal SliderAutomationPeer(Slider owner)
            : base(owner)
        {
            _owner = owner;
        }

        public bool IsReadOnly => !_owner.IsEnabled;

        public double LargeChange => _owner.Step * 10;

        public double Maximum => _owner.Maximum;

        public double Minimum => _owner.Minimum;

        public double SmallChange => _owner.Step;

        public double Value => _owner.Value;

        public void SetValue(double value)
        {
            _owner.Value = _owner.Coerce(value);
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Slider;
        }

        protected override object GetPatternCore(PatternInterface patternInterface)
        {
            return patternInterface == PatternInterface.RangeValue ? this : base.GetPatternCore(patternInterface);
        }
    }
}
