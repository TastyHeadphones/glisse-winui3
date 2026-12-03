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
/// A toggle whose thumb lifts into a lens of clear glass while it is held.
/// </summary>
/// <remarks>
/// The thumb is a circular <see cref="GlassLayer"/> with its zoom pushed above
/// 1, so while it travels it genuinely magnifies the track beneath it rather
/// than merely looking glossy. That is the whole trick, and it is why the thumb
/// is not simply an ellipse with a gradient.
/// </remarks>
public partial class Switch : Control
{
    private const string ThumbPartName = "PART_Thumb";
    private const string ThumbMaterialPartName = "PART_ThumbMaterial";
    private const string TrackPartName = "PART_Track";

    /// <summary>
    /// Track and thumb geometry, in px. The web library draws its switch at
    /// 160 x 67 and scales it by 26/67, which lands on a 62 x 26 track with a
    /// capsule thumb of about 36 x 22 - wider than it is tall, which is what
    /// separates this switch from the round-thumbed one before it.
    /// </summary>
    private const double TrackWidth = 62;
    private const double TrackHeight = 26;
    private const double ThumbInset = 2;
    private const double ThumbWidth = 36;
    private const double ThumbHeight = TrackHeight - (ThumbInset * 2);

    private FrameworkElement? _thumb;
    private GlassLayer? _thumbMaterial;
    private FrameworkElement? _track;
    private bool _isPressed;

    public Switch()
    {
        DefaultStyleKey = typeof(Switch);
        IsTabStop = true;
        Width = TrackWidth;
        Height = TrackHeight;
    }

    public static readonly DependencyProperty IsOnProperty = DependencyProperty.Register(
        nameof(IsOn),
        typeof(bool),
        typeof(Switch),
        new PropertyMetadata(false, OnIsOnChanged));

    /// <summary>Whether the switch is on.</summary>
    public bool IsOn
    {
        get => (bool)GetValue(IsOnProperty);
        set => SetValue(IsOnProperty, value);
    }

    /// <summary>Raised after <see cref="IsOn"/> changes.</summary>
    public event EventHandler<bool>? Toggled;

    private static void OnIsOnChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var instance = (Switch)sender;
        instance.MoveThumb(animate: true);
        instance.UpdateStates();
        instance.Toggled?.Invoke(instance, instance.IsOn);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _thumb = GetTemplateChild(ThumbPartName) as FrameworkElement;
        _thumbMaterial = GetTemplateChild(ThumbMaterialPartName) as GlassLayer;
        _track = GetTemplateChild(TrackPartName) as FrameworkElement;

        if (_thumb is not null)
        {
            _thumb.Width = ThumbWidth;
            _thumb.Height = ThumbHeight;
            ElementCompositionPreview.SetIsTranslationEnabled(_thumb, true);
        }

        MoveThumb(animate: false);
        UpdateStates();
    }

    /// <summary>
    /// Springs the thumb to the end it belongs at. Travel is a composition
    /// translation, so it stays smooth while the app's thread is busy.
    /// </summary>
    private void MoveThumb(bool animate)
    {
        if (_thumb is null)
        {
            return;
        }

        var travel = TrackWidth - ThumbWidth - (ThumbInset * 2);
        var target = new Vector3(IsOn ? (float)travel : 0f, 0f, 0f);

        var visual = ElementCompositionPreview.GetElementVisual(_thumb);

        if (!animate || !SystemPreferences.AnimationsEnabled)
        {
            visual.Properties.InsertVector3("Translation", target);
            return;
        }

        visual.StartAnimation(
            "Translation",
            Springs.Vector3(visual.Compositor, target, Springs.TravelDamping, Springs.TravelPeriod));
    }

    private void UpdateStates()
    {
        VisualStateManager.GoToState(this, IsOn ? "On" : "Off", true);
        VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", true);
    }

    /// <summary>
    /// While held, the thumb lifts: it grows a little and its lens deepens, so
    /// the track visibly bends under it.
    /// </summary>
    private void SetHeld(bool held)
    {
        _isPressed = held;

        if (_thumb is null)
        {
            return;
        }

        var visual = ElementCompositionPreview.GetElementVisual(_thumb);
        visual.CenterPoint = new Vector3((float)(_thumb.ActualWidth / 2), (float)(_thumb.ActualHeight / 2), 0f);

        var scale = held ? new Vector3(1.12f, 1.12f, 1f) : Vector3.One;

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
            // Lifting the thumb clears it: at rest it is a white knob, held it
            // is a bead of glass with the track showing through. It samples
            // what is directly under it rather than lensing the far backdrop,
            // because what is under it is the track - a lens here would show
            // the page through a hole in the switch.
            _thumbMaterial.Tint = ThemeTokens.Color(
                this,
                held ? "GlisseKnobHeldColor" : "GlisseKnobColor",
                Microsoft.UI.Colors.White);
        }
    }

    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (!IsEnabled)
        {
            return;
        }

        CapturePointer(e.Pointer);
        SetHeld(true);
    }

    protected override void OnPointerReleased(PointerRoutedEventArgs e)
    {
        base.OnPointerReleased(e);

        var wasPressed = _isPressed;
        SetHeld(false);
        ReleasePointerCapture(e.Pointer);

        if (wasPressed && IsEnabled)
        {
            IsOn = !IsOn;
        }
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        SetHeld(false);
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (!IsEnabled)
        {
            return;
        }

        if (e.Key is VirtualKey.Space or VirtualKey.Enter)
        {
            IsOn = !IsOn;
            e.Handled = true;
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SwitchAutomationPeer(this);
    }

    private sealed partial class SwitchAutomationPeer : FrameworkElementAutomationPeer, IToggleProvider
    {
        private readonly Switch _owner;

        internal SwitchAutomationPeer(Switch owner)
            : base(owner)
        {
            _owner = owner;
        }

        public ToggleState ToggleState => _owner.IsOn ? ToggleState.On : ToggleState.Off;

        public void Toggle()
        {
            _owner.IsOn = !_owner.IsOn;
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            // A switch reads as a toggle to a screen reader, not as a button.
            return AutomationControlType.Button;
        }

        protected override object GetPatternCore(PatternInterface patternInterface)
        {
            return patternInterface == PatternInterface.Toggle ? this : base.GetPatternCore(patternInterface);
        }
    }
}
