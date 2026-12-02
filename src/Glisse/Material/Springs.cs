using System.Numerics;
using Microsoft.UI.Composition;

namespace Glisse;

/// <summary>
/// The spring curves every Glisse animation settles on. Glisse's springs are
/// critically-to-slightly-underdamped; these constants reproduce its feel.
/// </summary>
internal static class Springs
{
    /// <summary>A press answering immediately: fast, barely any overshoot.</summary>
    internal const float PressDamping = 0.82f;

    /// <summary>A release springing back with a touch of life.</summary>
    internal const float ReleaseDamping = 0.62f;

    /// <summary>A thumb or a lens travelling across a track.</summary>
    internal const float TravelDamping = 0.70f;

    internal static readonly TimeSpan PressPeriod = TimeSpan.FromMilliseconds(30);
    internal static readonly TimeSpan ReleasePeriod = TimeSpan.FromMilliseconds(45);
    internal static readonly TimeSpan TravelPeriod = TimeSpan.FromMilliseconds(55);

    /*
        The overlays are the one place the web library states its springs as
        stiffness and damping rather than as a feel, so they are converted here
        once instead of being guessed at. For x'' + c*x' + k*x = 0 the undamped
        period is 2*pi/sqrt(k) and the damping ratio is c/(2*sqrt(k)), which is
        exactly what composition's natural-motion springs take.

            dialog / modal open   k=520 c=42  ->  276ms, 0.92
            dialog / modal close  k=900 c=60  ->  209ms, 1.00
            sheet settling        k=380 c=39  ->  322ms, 1.00
            sheet thrown          k=380 c=31  ->  322ms, 0.80
    */

    /// <summary>An overlay growing or sliding into place.</summary>
    internal const float OverlayOpenDamping = 0.92f;

    /// <summary>An overlay leaving: critically damped, so it does not bounce out.</summary>
    internal const float OverlayCloseDamping = 1.0f;

    /// <summary>A sheet coming to rest on a snap point after a slow release.</summary>
    internal const float SheetSettleDamping = 1.0f;

    /// <summary>A sheet carried to a snap point by a flick.</summary>
    internal const float SheetThrownDamping = 0.80f;

    internal static readonly TimeSpan OverlayOpenPeriod = TimeSpan.FromMilliseconds(276);
    internal static readonly TimeSpan OverlayClosePeriod = TimeSpan.FromMilliseconds(209);
    internal static readonly TimeSpan SheetPeriod = TimeSpan.FromMilliseconds(322);

    internal static SpringVector3NaturalMotionAnimation Vector3(
        Compositor compositor,
        Vector3 finalValue,
        float dampingRatio,
        TimeSpan period)
    {
        var animation = compositor.CreateSpringVector3Animation();
        animation.DampingRatio = dampingRatio;
        animation.Period = period;
        animation.FinalValue = finalValue;
        return animation;
    }

    internal static SpringScalarNaturalMotionAnimation Scalar(
        Compositor compositor,
        float finalValue,
        float dampingRatio,
        TimeSpan period)
    {
        var animation = compositor.CreateSpringScalarAnimation();
        animation.DampingRatio = dampingRatio;
        animation.Period = period;
        animation.FinalValue = finalValue;
        return animation;
    }
}
