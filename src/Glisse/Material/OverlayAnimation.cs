using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;

namespace Glisse;

/// <summary>
/// How a dialog or a modal arrives and leaves: it grows out of the middle of
/// the window while the page dims behind it.
/// </summary>
internal static class OverlayAnimation
{
    /// <summary>
    /// Springs <paramref name="card"/> between its closed scale and full size,
    /// fading <paramref name="scrim"/> with it. <paramref name="onClosed"/> runs
    /// once a closing animation has finished, so the popup can come down only
    /// after the card has gone.
    /// </summary>
    internal static void Grow(
        FrameworkElement card,
        UIElement? scrim,
        bool opening,
        float closedScale,
        Action onClosed)
    {
        var visual = ElementCompositionPreview.GetElementVisual(card);

        visual.CenterPoint = new Vector3(
            (float)(card.ActualWidth / 2d),
            (float)(card.ActualHeight / 2d),
            0f);

        var closed = new Vector3(closedScale, closedScale, 1f);

        if (!SystemPreferences.AnimationsEnabled)
        {
            visual.Scale = opening ? Vector3.One : closed;
            visual.Opacity = opening ? 1f : 0f;

            if (scrim is not null)
            {
                ElementCompositionPreview.GetElementVisual(scrim).Opacity = opening ? 1f : 0f;
            }

            if (!opening)
            {
                onClosed();
            }

            return;
        }

        var compositor = visual.Compositor;
        var damping = opening ? Springs.OverlayOpenDamping : Springs.OverlayCloseDamping;
        var period = opening ? Springs.OverlayOpenPeriod : Springs.OverlayClosePeriod;

        if (opening)
        {
            visual.Scale = closed;
            visual.Opacity = 0f;
        }

        var batch = opening
            ? null
            : compositor.CreateScopedBatch(CompositionBatchTypes.Animation);

        visual.StartAnimation(
            "Scale",
            Springs.Vector3(compositor, opening ? Vector3.One : closed, damping, period));

        // The web library ramps the card solid over the first 60% of the
        // spring, so it is opaque well before the spring has settled.
        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(0f, opening ? 0f : 1f);
        fade.InsertKeyFrame(0.6f, opening ? 1f : 0.2f);
        fade.InsertKeyFrame(1f, opening ? 1f : 0f);
        fade.Duration = period;
        visual.StartAnimation("Opacity", fade);

        if (scrim is not null)
        {
            var scrimVisual = ElementCompositionPreview.GetElementVisual(scrim);
            var scrimFade = compositor.CreateScalarKeyFrameAnimation();
            scrimFade.InsertKeyFrame(0f, opening ? 0f : 1f);
            scrimFade.InsertKeyFrame(1f, opening ? 1f : 0f);
            scrimFade.Duration = period;
            scrimVisual.StartAnimation("Opacity", scrimFade);
        }

        if (batch is null)
        {
            return;
        }

        batch.Completed += (_, _) => onClosed();
        batch.End();
    }
}
