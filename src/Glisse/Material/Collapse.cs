using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.Foundation;

namespace Glisse;

/// <summary>
/// Opens and closes a strip of rows by its height, on the web library's own
/// curve.
/// </summary>
/// <remarks>
/// Height is a layout property, so this is a dependent animation and has to say
/// so. The curve is the stylesheet's
/// <c>cubic-bezier(0.32, 0.72, 0, 1)</c> written out as a key spline, which
/// reproduces it exactly rather than approximating it with a stock ease.
/// </remarks>
internal static class Collapse
{
    private static readonly TimeSpan Duration = TimeSpan.FromMilliseconds(350);

    internal static void Apply(FrameworkElement target, bool open, bool animate)
    {
        if (!animate || !SystemPreferences.AnimationsEnabled)
        {
            target.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            target.Height = open ? double.NaN : 0d;
            return;
        }

        if (open)
        {
            target.Visibility = Visibility.Visible;
            target.Height = double.NaN;

            // Measure at the width it will actually have, so a wrapping label
            // does not animate to the wrong height.
            var width = target.ActualWidth > 0 ? target.ActualWidth : double.PositiveInfinity;
            target.Measure(new Size(width, double.PositiveInfinity));

            Run(target, 0d, target.DesiredSize.Height, () => target.Height = double.NaN);
            return;
        }

        var from = target.ActualHeight;
        Run(target, from, 0d, () => target.Visibility = Visibility.Collapsed);
    }

    private static void Run(FrameworkElement target, double from, double to, Action completed)
    {
        target.Height = from;

        var frames = new DoubleAnimationUsingKeyFrames
        {
            EnableDependentAnimation = true,
            Duration = Duration,
        };

        frames.KeyFrames.Add(new DiscreteDoubleKeyFrame
        {
            KeyTime = TimeSpan.Zero,
            Value = from,
        });

        frames.KeyFrames.Add(new SplineDoubleKeyFrame
        {
            KeyTime = Duration,
            Value = to,
            KeySpline = new KeySpline
            {
                ControlPoint1 = new Point(0.32, 0.72),
                ControlPoint2 = new Point(0, 1),
            },
        });

        Storyboard.SetTarget(frames, target);
        Storyboard.SetTargetProperty(frames, "Height");

        var storyboard = new Storyboard();
        storyboard.Children.Add(frames);
        storyboard.Completed += (_, _) => completed();
        storyboard.Begin();
    }
}
