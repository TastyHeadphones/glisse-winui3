using System.Numerics;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Effects;
using Microsoft.UI;
using Microsoft.UI.Composition;
using Windows.Graphics.Effects;
using Windows.UI;

namespace Glisse;

/// <summary>
/// Builds the composition effect graph that *is* Liquid Glass.
/// </summary>
/// <remarks>
/// <para>The graph, backdrop first:</para>
/// <list type="number">
///   <item><description>
///     The backdrop the caller hands over: normally
///     <see cref="Compositor.CreateBackdropBrush"/>, the live pixels behind
///     the surface, and for a lens a capture of the element marked with
///     <see cref="GlassBackdrop.IsSourceProperty"/>, already magnified.
///     Magnification cannot happen inside this graph - the compositor rejects
///     any attempt to transform a backdrop brush - so <c>--lg-glass-zoom</c>
///     lives in <see cref="GlassLayer"/>, where the capture is made.
///   </description></item>
///   <item><description>
///     <see cref="GaussianBlurEffect"/> — the frost, <c>--lg-blur</c>.
///   </description></item>
///   <item><description>
///     <see cref="SaturationEffect"/> — glass deepens the colour it passes;
///     without this the frost reads as grey haze.
///   </description></item>
///   <item><description>
///     <see cref="CompositeEffect"/> over a <see cref="ColorSourceEffect"/> —
///     the tint, <c>--lg-glass</c>.
///   </description></item>
/// </list>
/// <para>
/// The blur amount is declared animatable so a press can deepen the frost
/// without rebuilding the graph.
/// </para>
/// </remarks>
internal static class GlassBrushFactory
{
    /// <summary>The animatable path a caller may drive after the brush is built.</summary>
    internal const string BlurAmountProperty = "Frost.BlurAmount";

    /// <summary>Numbers that fully describe one piece of glass.</summary>
    internal readonly record struct Recipe(
        GlassVariant Variant,
        Color Tint,
        float BlurAmount,
        float Saturation);

    /// <summary>
    /// The frost and saturation each variant settles on, before the caller's
    /// own <c>--lg-blur</c> is taken into account.
    /// </summary>
    internal static (float BlurScale, float Saturation) VariantProfile(GlassVariant variant) =>
        variant switch
        {
            // Lets the backdrop through: barely softened, colour pushed hard so
            // what is behind stays legible as itself.
            GlassVariant.Clear => (0.22f, 1.55f),

            // A free-standing panel: full frost.
            GlassVariant.Regular => (1.0f, 1.28f),

            // The glass controls are made of: frosted enough for a label.
            _ => (0.72f, 1.35f),
        };

    /// <param name="compositor">The compositor the glass is drawn by.</param>
    /// <param name="recipe">The numbers describing this piece of glass.</param>
    /// <param name="backdrop">
    /// Makes the pixels the glass samples. It is a factory rather than a brush
    /// so that an opaque fallback costs nothing: under reduced transparency
    /// nothing is sampled at all, and a capture is never set up.
    /// </param>
    internal static CompositionBrush Create(
        Compositor compositor,
        Recipe recipe,
        Func<CompositionBrush> backdrop)
    {
        // Under reduced transparency or high contrast there is no sampling at
        // all: glass becomes a plain opaque surface. Doing this here rather
        // than in each control keeps the decision in one place.
        if (SystemPreferences.GlassIsOpaque)
        {
            return compositor.CreateColorBrush(Opaque(recipe.Tint));
        }

        IGraphicsEffectSource source = new CompositionEffectSourceParameter("Backdrop");

        var (blurScale, variantSaturation) = VariantProfile(recipe.Variant);

        IGraphicsEffectSource frosted = new GaussianBlurEffect
        {
            Name = "Frost",
            Source = source,
            BlurAmount = MathF.Max(0f, recipe.BlurAmount * blurScale),
            // Hard keeps the blur from fading out at the surface's edge, which
            // would read as a soft vignette instead of a cut piece of glass.
            BorderMode = EffectBorderMode.Hard,
            Optimization = EffectOptimization.Balanced,
        };

        frosted = new SaturationEffect
        {
            Source = frosted,
            Saturation = Math.Clamp(recipe.Saturation * variantSaturation, 0f, 10f),
        };

        var tinted = new CompositeEffect
        {
            Mode = CanvasComposite.SourceOver,
            Sources = { frosted, new ColorSourceEffect { Name = "Tint", Color = recipe.Tint } },
        };

        using var factory = compositor.CreateEffectFactory(tinted, new[] { BlurAmountProperty });
        var brush = factory.CreateBrush();
        brush.SetSourceParameter("Backdrop", backdrop());
        return brush;
    }

    /// <summary>
    /// The tint, flattened onto the theme's base so an opaque fallback keeps
    /// the glass's hue instead of turning into a grey slab.
    /// </summary>
    private static Color Opaque(Color tint)
    {
        if (tint.A == 255)
        {
            return tint;
        }

        // Composite over mid-grey: the average of what glass usually sits on,
        // and it keeps both light and dark themes readable.
        const byte Base = 128;
        var alpha = tint.A / 255f;
        return ColorHelper.FromArgb(
            255,
            Blend(tint.R, Base, alpha),
            Blend(tint.G, Base, alpha),
            Blend(tint.B, Base, alpha));
    }

    private static byte Blend(byte over, byte under, float alpha) =>
        (byte)Math.Clamp((over * alpha) + (under * (1f - alpha)), 0f, 255f);
}
