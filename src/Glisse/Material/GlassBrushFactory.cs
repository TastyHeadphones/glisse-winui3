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
/// The graph is compiled once per compositor and every piece of glass is a
/// brush made from that one factory. What differs between two pieces - how
/// far it frosts, how hard it pushes colour, its tint - is declared animatable
/// and set on each brush, so a hundred surfaces cost one shader, and a press
/// can deepen the frost without rebuilding anything.
/// </para>
/// </remarks>
internal static class GlassBrushFactory
{
    /// <summary>The animatable path a caller may drive after the brush is built.</summary>
    internal const string BlurAmountProperty = "Frost.BlurAmount";

    private const string SaturationProperty = "Deepen.Saturation";
    private const string TintProperty = "Tint.Color";

    // One compositor per UI thread, and so one factory per UI thread.
    [ThreadStatic]
    private static Compositor? cachedCompositor;

    [ThreadStatic]
    private static CompositionEffectFactory? cachedFactory;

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
            // Lets the backdrop through: css:lg-blur is half a pixel on clear
            // glass, so what is behind stays legible as itself.
            GlassVariant.Clear => (0.08f, 1.5f),

            // A free-standing pane: full frost, and upstream's saturate(1.5).
            GlassVariant.Regular => (1.0f, 1.5f),

            // The field's glass, which controls are made of: thinner, and
            // pushed harder in colour (css:lg-field-saturate, 1.7 to 1.95).
            _ => (0.7f, 1.8f),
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

        var (blurScale, variantSaturation) = VariantProfile(recipe.Variant);

        var brush = Factory(compositor).CreateBrush();

        brush.Properties.InsertScalar(BlurAmountProperty, MathF.Max(0f, recipe.BlurAmount * blurScale));
        brush.Properties.InsertScalar(SaturationProperty, Math.Clamp(recipe.Saturation * variantSaturation, 0f, 2f));
        brush.Properties.InsertColor(TintProperty, recipe.Tint);
        brush.SetSourceParameter("Backdrop", backdrop());
        return brush;
    }

    /// <summary>
    /// The compiled graph for <paramref name="compositor"/>, built the first
    /// time it is asked for.
    /// </summary>
    /// <remarks>
    /// The factory is kept, never closed. A brush goes on drawing through the
    /// graph its factory compiled, and closing the factory under it - which is
    /// what disposing one does - can leave a brush that draws nothing at all.
    /// </remarks>
    private static CompositionEffectFactory Factory(Compositor compositor)
    {
        if (cachedFactory is not null && Equals(cachedCompositor, compositor))
        {
            return cachedFactory;
        }

        IGraphicsEffectSource frosted = new GaussianBlurEffect
        {
            Name = "Frost",
            Source = new CompositionEffectSourceParameter("Backdrop"),
            BlurAmount = 8f,
            // Hard keeps the blur from fading out at the surface's edge, which
            // would read as a soft vignette instead of a cut piece of glass.
            BorderMode = EffectBorderMode.Hard,
            Optimization = EffectOptimization.Balanced,
        };

        frosted = new SaturationEffect
        {
            Name = "Deepen",
            Source = frosted,
            Saturation = 1.5f,
        };

        var tinted = new CompositeEffect
        {
            Mode = CanvasComposite.SourceOver,
            Sources =
            {
                frosted,
                new ColorSourceEffect { Name = "Tint", Color = Color.FromArgb(0, 255, 255, 255) },
            },
        };

        cachedFactory = compositor.CreateEffectFactory(
            tinted,
            new[] { BlurAmountProperty, SaturationProperty, TintProperty });
        cachedCompositor = compositor;
        return cachedFactory;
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
