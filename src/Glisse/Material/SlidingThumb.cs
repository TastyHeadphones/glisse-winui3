using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using Windows.Foundation;

namespace Glisse;

/// <summary>
/// Moves and resizes a thumb so it sits exactly over the selected one of a row
/// of items, springing between them.
/// </summary>
/// <remarks>
/// <para>
/// Both <see cref="Glisse.Controls.SegmentedControl"/> and
/// <see cref="Glisse.Controls.TabBar"/> are "a row of things under a thumb that
/// lifts into a lens". The geometry is identical and only the item chrome
/// differs, so the travel lives here rather than twice.
/// </para>
/// <para>
/// Translation and scale run on the compositor; the thumb's layout width is set
/// once to the widest it will be, and scale does the rest. Animating Width
/// would force a layout pass per frame.
/// </para>
/// </remarks>
internal sealed class SlidingThumb
{
    private readonly FrameworkElement _thumb;
    private readonly FrameworkElement _container;

    private double _baseWidth = 1d;

    internal SlidingThumb(FrameworkElement thumb, FrameworkElement container)
    {
        _thumb = thumb;
        _container = container;
        ElementCompositionPreview.SetIsTranslationEnabled(_thumb, true);
    }

    /// <summary>
    /// Puts the thumb over <paramref name="target"/>. Call after layout: the
    /// target's size is read from its arranged bounds.
    /// </summary>
    internal void MoveTo(FrameworkElement? target, bool animate)
    {
        if (target is null || target.ActualWidth <= 0 || _container.ActualWidth <= 0)
        {
            _thumb.Visibility = Visibility.Collapsed;
            return;
        }

        _thumb.Visibility = Visibility.Visible;

        var bounds = target
            .TransformToVisual(_container)
            .TransformBounds(new Rect(0, 0, target.ActualWidth, target.ActualHeight));

        // The thumb keeps one layout width and is scaled to each item, so no
        // frame of the animation costs a measure pass.
        if (_baseWidth <= 1d)
        {
            _baseWidth = bounds.Width;
            _thumb.Width = _baseWidth;
            _thumb.Height = bounds.Height;
        }

        var scaleX = (float)(bounds.Width / _baseWidth);
        var visual = ElementCompositionPreview.GetElementVisual(_thumb);

        // Scale about the left edge, so the thumb's left edge and its offset
        // stay independent of each other.
        visual.CenterPoint = Vector3.Zero;

        var offset = new Vector3((float)bounds.Left, (float)bounds.Top, 0f);
        var scale = new Vector3(scaleX, 1f, 1f);

        if (!animate || !SystemPreferences.AnimationsEnabled)
        {
            visual.Properties.InsertVector3("Translation", offset);
            visual.Scale = scale;
            return;
        }

        visual.StartAnimation(
            "Translation",
            Springs.Vector3(visual.Compositor, offset, Springs.TravelDamping, Springs.TravelPeriod));

        visual.StartAnimation(
            "Scale",
            Springs.Vector3(visual.Compositor, scale, Springs.TravelDamping, Springs.TravelPeriod));
    }

    /// <summary>
    /// Forget the measured base width, so the next <see cref="MoveTo"/> takes
    /// its sizing afresh. Call when the items change.
    /// </summary>
    internal void Invalidate()
    {
        _baseWidth = 0d;
    }
}
