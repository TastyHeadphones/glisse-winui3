using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;

namespace Glisse.Controls;

/// <summary>
/// A bar that fills as something gets done, as on macOS.
/// </summary>
/// <remarks>
/// Leave <see cref="Value"/> at NaN and the bar is indeterminate: a lozenge
/// sweeps along the track instead of filling it.
/// </remarks>
public partial class Progress : Control
{
    private const string TrackPartName = "PART_Track";
    private const string FillPartName = "PART_Fill";
    private const string IndeterminatePartName = "PART_Indeterminate";

    private FrameworkElement? _track;
    private FrameworkElement? _fill;
    private FrameworkElement? _indeterminate;
    private Storyboard? _sweep;

    public Progress()
    {
        DefaultStyleKey = typeof(Progress);
        SizeChanged += (_, _) => UpdateFill();
        Unloaded += (_, _) => _sweep?.Stop();
    }

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(double),
        typeof(Progress),
        new PropertyMetadata(double.NaN, OnValueChanged));

    /// <summary>
    /// 0 to <see cref="Maximum"/>. Left as NaN, the bar is indeterminate.
    /// </summary>
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
        nameof(Maximum),
        typeof(double),
        typeof(Progress),
        new PropertyMetadata(1d, OnValueChanged));

    /// <summary>The value that means done. 1 by default, as in the web library.</summary>
    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>True while no <see cref="Value"/> is set.</summary>
    public bool IsIndeterminate => double.IsNaN(Value);

    private static void OnValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((Progress)sender).UpdateFill();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _track = GetTemplateChild(TrackPartName) as FrameworkElement;
        _fill = GetTemplateChild(FillPartName) as FrameworkElement;
        _indeterminate = GetTemplateChild(IndeterminatePartName) as FrameworkElement;

        UpdateFill();
    }

    private void UpdateFill()
    {
        if (_track is null || _fill is null)
        {
            return;
        }

        var trackWidth = _track.ActualWidth;

        if (IsIndeterminate)
        {
            _fill.Width = 0;
            StartSweep(trackWidth);
            VisualStateManager.GoToState(this, "Indeterminate", true);
            return;
        }

        StopSweep();
        VisualStateManager.GoToState(this, "Determinate", true);

        var maximum = Maximum <= 0 ? 1d : Maximum;
        var fraction = Math.Clamp(Value / maximum, 0d, 1d);
        _fill.Width = trackWidth * fraction;
    }

    private void StartSweep(double trackWidth)
    {
        StopSweep();

        if (_indeterminate is null || trackWidth <= 0 || !SystemPreferences.AnimationsEnabled)
        {
            return;
        }

        var lozengeWidth = Math.Max(24d, trackWidth * 0.3d);
        _indeterminate.Width = lozengeWidth;

        var slide = new DoubleAnimationUsingKeyFrames
        {
            Duration = TimeSpan.FromMilliseconds(1400),
            RepeatBehavior = RepeatBehavior.Forever,
        };

        // Easing in and out at each end is what keeps an indeterminate bar from
        // reading as a mechanical scan.
        slide.KeyFrames.Add(new EasingDoubleKeyFrame
        {
            KeyTime = TimeSpan.Zero,
            Value = -lozengeWidth,
        });

        slide.KeyFrames.Add(new EasingDoubleKeyFrame
        {
            KeyTime = TimeSpan.FromMilliseconds(1400),
            Value = trackWidth,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
        });

        var transform = new TranslateTransform();
        _indeterminate.RenderTransform = transform;

        Storyboard.SetTarget(slide, transform);
        Storyboard.SetTargetProperty(slide, "X");

        _sweep = new Storyboard();
        _sweep.Children.Add(slide);
        _sweep.Begin();
    }

    private void StopSweep()
    {
        _sweep?.Stop();
        _sweep = null;
    }
}
