using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Shapes;

namespace Glisse.Controls;

/// <summary>
/// Spokes that light in turn while something of unknown length goes on, as on
/// macOS.
/// </summary>
/// <remarks>
/// Inside a button, use <see cref="Button.IsLoading"/> instead of placing one
/// by hand.
/// </remarks>
public partial class Spinner : Control
{
    private const string SpokesPartName = "PART_Spokes";

    /// <summary>macOS draws twelve spokes, and the count is what sets the rhythm.</summary>
    private const int SpokeCount = 12;

    /// <summary>How long one full turn takes.</summary>
    private static readonly TimeSpan Revolution = TimeSpan.FromMilliseconds(900);

    private Panel? _spokes;
    private Storyboard? _storyboard;

    public Spinner()
    {
        DefaultStyleKey = typeof(Spinner);

        if (string.IsNullOrEmpty(AutomationProperties.GetName(this)))
        {
            AutomationProperties.SetName(this, "Loading");
        }

        Loaded += (_, _) => Start();
        Unloaded += (_, _) => Stop();
        IsEnabledChanged += (_, _) => { };
    }

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size),
        typeof(GlisseSize),
        typeof(Spinner),
        new PropertyMetadata(GlisseSize.Medium, OnSizeChanged));

    /// <summary>16, 20 or 32 px wide for small, medium and large.</summary>
    public GlisseSize Size
    {
        get => (GlisseSize)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>The spinner's width and height in px, from its <see cref="Size"/>.</summary>
    public double Extent => Size switch
    {
        GlisseSize.Small => 16d,
        GlisseSize.Large => 32d,
        _ => 20d,
    };

    private static void OnSizeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((Spinner)sender).Rebuild();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _spokes = GetTemplateChild(SpokesPartName) as Panel;
        Rebuild();
    }

    /// <summary>
    /// Lays the spokes out around the centre. Built in code rather than markup
    /// because the geometry depends on the size and the count together, and a
    /// twelve-way template would have to repeat every number twelve times.
    /// </summary>
    private void Rebuild()
    {
        Width = Extent;
        Height = Extent;

        if (_spokes is null)
        {
            return;
        }

        Stop();
        _spokes.Children.Clear();

        var extent = Extent;
        var centre = extent / 2d;
        var thickness = Math.Max(1.25d, extent * 0.1d);
        var length = extent * 0.28d;
        var inset = extent * 0.14d;

        var storyboard = new Storyboard { RepeatBehavior = RepeatBehavior.Forever };

        for (var index = 0; index < SpokeCount; index++)
        {
            var spoke = new Rectangle
            {
                Width = thickness,
                Height = length,
                RadiusX = thickness / 2d,
                RadiusY = thickness / 2d,
                Fill = Foreground,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                // Place it at the top centre, then rotate it about the middle
                // of the spinner so every spoke sits on the same circle.
                Margin = new Thickness(centre - (thickness / 2d), inset, 0, 0),
                RenderTransformOrigin = new Windows.Foundation.Point(0.5, 0.5),
                Opacity = 0.15,
            };

            var angle = index * (360d / SpokeCount);
            spoke.RenderTransform = new RotateTransform
            {
                Angle = angle,
                CenterX = thickness / 2d,
                CenterY = centre - inset,
            };

            _spokes.Children.Add(spoke);

            // Each spoke brightens a twelfth of a turn after the one before it,
            // which is what reads as motion rather than a pulsing ring.
            var fade = new DoubleAnimationUsingKeyFrames
            {
                BeginTime = TimeSpan.FromMilliseconds(Revolution.TotalMilliseconds * index / SpokeCount),
                Duration = Revolution,
                RepeatBehavior = RepeatBehavior.Forever,
            };

            fade.KeyFrames.Add(new LinearDoubleKeyFrame
            {
                KeyTime = TimeSpan.Zero,
                Value = 1.0,
            });

            fade.KeyFrames.Add(new LinearDoubleKeyFrame
            {
                KeyTime = Revolution,
                Value = 0.15,
            });

            Storyboard.SetTarget(fade, spoke);
            Storyboard.SetTargetProperty(fade, "Opacity");
            storyboard.Children.Add(fade);
        }

        _storyboard = storyboard;

        if (IsLoaded)
        {
            Start();
        }
    }

    private void Start()
    {
        // Under reduced motion the spokes hold at an even, dim ring rather than
        // chasing each other.
        if (!SystemPreferences.AnimationsEnabled)
        {
            return;
        }

        _storyboard?.Begin();
    }

    private void Stop()
    {
        _storyboard?.Stop();
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SpinnerAutomationPeer(this);
    }

    private sealed partial class SpinnerAutomationPeer : FrameworkElementAutomationPeer
    {
        internal SpinnerAutomationPeer(Spinner owner)
            : base(owner)
        {
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.ProgressBar;
        }
    }
}
