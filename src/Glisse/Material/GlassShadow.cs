using System.Numerics;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using Windows.Foundation;
using Windows.UI;

namespace Glisse;

/// <summary>
/// The shadow a floating piece of glass casts on what is under it.
/// </summary>
/// <remarks>
/// <para>
/// Glass is see-through, so its shadow cannot simply be drawn behind it: the
/// material samples whatever is behind, and would pick up its own shadow and
/// go grey in the middle. A CSS <c>box-shadow</c> never has this problem
/// because the browser only paints it outside the box. This element does the
/// same by hand - the shadow is cast by a shape the size of the glass, and
/// then everything inside that shape is clipped away, leaving only the part
/// that falls on the page.
/// </para>
/// <para>
/// Put it first among the children of the element that moves, so it is drawn
/// under the glass and travels with it. It must not sit inside a panel that
/// has a <c>CornerRadius</c>: such a panel clips its children to its own
/// rounded outline, and a shadow lives entirely outside that outline.
/// </para>
/// </remarks>
public sealed partial class GlassShadow : FrameworkElement
{
    private ContainerVisual? _root;
    private IDisposable[] _parts = [];
    private Vector2 _builtForSize;

    public GlassShadow()
    {
        IsHitTestVisible = false;

        Loaded += (_, _) => Rebuild();
        Unloaded += (_, _) => Release();
        SizeChanged += (_, _) => Rebuild();
    }

    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
        nameof(CornerRadius),
        typeof(CornerRadius),
        typeof(GlassShadow),
        new PropertyMetadata(default(CornerRadius), OnChanged));

    /// <summary>The corners of the glass casting the shadow.</summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
        nameof(Color),
        typeof(Color),
        typeof(GlassShadow),
        new PropertyMetadata(Color.FromArgb(0x1F, 0x19, 0x19, 0x23), OnChanged));

    /// <summary>
    /// The shadow's colour, alpha included: <c>--lg-shadow</c>. Fully
    /// transparent casts nothing and builds nothing.
    /// </summary>
    public Color Color
    {
        get => (Color)GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    public static readonly DependencyProperty BlurRadiusProperty = DependencyProperty.Register(
        nameof(BlurRadius),
        typeof(double),
        typeof(GlassShadow),
        new PropertyMetadata(20d, OnChanged));

    /// <summary>
    /// How soft the shadow is. This is the blur's standard deviation, which is
    /// half the blur length a CSS <c>box-shadow</c> is written with: upstream's
    /// <c>0 12px 40px</c> is 20 here.
    /// </summary>
    public double BlurRadius
    {
        get => (double)GetValue(BlurRadiusProperty);
        set => SetValue(BlurRadiusProperty, value);
    }

    public static readonly DependencyProperty OffsetYProperty = DependencyProperty.Register(
        nameof(OffsetY),
        typeof(double),
        typeof(GlassShadow),
        new PropertyMetadata(12d, OnChanged));

    /// <summary>How far below the glass the shadow falls.</summary>
    public double OffsetY
    {
        get => (double)GetValue(OffsetYProperty);
        set => SetValue(OffsetYProperty, value);
    }

    private static void OnChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var shadow = (GlassShadow)sender;
        shadow._builtForSize = Vector2.Zero;
        shadow.Rebuild();
    }

    // The shadow takes no room of its own: it is exactly as large as the slot
    // it is given, which is the glass it belongs to.
    protected override Size MeasureOverride(Size availableSize) => new Size(0, 0);

    protected override Size ArrangeOverride(Size finalSize) => finalSize;

    private void Rebuild()
    {
        if (!IsLoaded)
        {
            return;
        }

        var size = new Vector2((float)ActualWidth, (float)ActualHeight);

        if (size.X <= 0 || size.Y <= 0 || Color.A == 0 || SystemPreferences.GlassIsOpaque)
        {
            Release();
            return;
        }

        if (_root is not null && size == _builtForSize)
        {
            return;
        }

        var compositor = ElementCompositionPreview.GetElementVisual(this).Compositor;

        var outline = Outline(compositor, size, CornerRadius);
        var hole = Hole(compositor, size, CornerRadius, (float)(BlurRadius * 3d) + MathF.Abs((float)OffsetY) + 8f);

        if (outline is null || hole is null)
        {
            // No usable graphics device. A missing shadow is a small loss; a
            // shadow smeared across the inside of the glass would not be.
            Release();
            return;
        }

        // The shape of the glass, drawn off to one side and used only as the
        // shadow's mask. The visual that carries the shadow paints nothing
        // itself, so there is no opaque caster on screen to peek out from
        // behind the glass - which a caster does, a pixel or two, whenever the
        // compositor shifts a flattened layer that the window's edge cuts.
        var caster = compositor.CreateShapeVisual();
        caster.Size = size;
        var shape = compositor.CreateSpriteShape(outline);
        var ink = compositor.CreateColorBrush(Microsoft.UI.Colors.Black);
        shape.FillBrush = ink;
        caster.Shapes.Add(shape);

        var surface = compositor.CreateVisualSurface();
        surface.SourceVisual = caster;
        surface.SourceSize = size;

        var mask = compositor.CreateSurfaceBrush(surface);
        mask.Stretch = CompositionStretch.None;
        mask.HorizontalAlignmentRatio = 0f;
        mask.VerticalAlignmentRatio = 0f;

        var shadow = compositor.CreateDropShadow();
        shadow.Color = Color;
        shadow.BlurRadius = (float)Math.Max(0d, BlurRadius);
        shadow.Offset = new Vector3(0f, (float)OffsetY, 0f);
        shadow.Mask = mask;

        var carrier = compositor.CreateSpriteVisual();
        carrier.Size = size;
        carrier.Shadow = shadow;

        // The shadow falls inside the outline as well as outside it. Glass is
        // see-through and would sample it and go grey, so that part is cut
        // away and only what lands on the page is left.
        var root = compositor.CreateContainerVisual();
        root.Size = size;
        root.Clip = hole;
        root.Children.InsertAtTop(carrier);

        Release();
        _root = root;
        _parts = [carrier, shadow, mask, surface, caster, ink];
        _builtForSize = size;
        ElementCompositionPreview.SetElementChildVisual(this, root);
    }

    private void Release()
    {
        if (_root is null)
        {
            return;
        }

        ElementCompositionPreview.SetElementChildVisual(this, null);
        _root.Dispose();
        _root = null;

        foreach (var part in _parts)
        {
            part.Dispose();
        }

        _parts = [];
        _builtForSize = Vector2.Zero;
    }

    private static CompositionGeometry? Outline(Compositor compositor, Vector2 size, CornerRadius radius)
    {
        try
        {
            using var geometry = RoundedOutline(size, radius);
            return compositor.CreatePathGeometry(new CompositionPath(geometry));
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// A clip that lets through everything within <paramref name="reach"/> of
    /// the glass except the glass's own outline.
    /// </summary>
    private static CompositionClip? Hole(Compositor compositor, Vector2 size, CornerRadius radius, float reach)
    {
        try
        {
            var device = CanvasDevice.GetSharedDevice();
            using var around = CanvasGeometry.CreateRectangle(
                device,
                -reach,
                -reach,
                size.X + (2f * reach),
                size.Y + (2f * reach));
            using var glass = RoundedOutline(size, radius);
            using var ring = around.CombineWith(glass, Matrix3x2.Identity, CanvasGeometryCombine.Exclude);

            return compositor.CreateGeometricClip(compositor.CreatePathGeometry(new CompositionPath(ring)));
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static CanvasGeometry RoundedOutline(Vector2 size, CornerRadius radius)
    {
        var device = CanvasDevice.GetSharedDevice();

        // A radius can never exceed half the shorter side, or the corners
        // overlap and the shape inverts.
        var limit = MathF.Min(size.X, size.Y) / 2f;
        var topLeft = (float)Math.Clamp(radius.TopLeft, 0d, limit);
        var topRight = (float)Math.Clamp(radius.TopRight, 0d, limit);
        var bottomRight = (float)Math.Clamp(radius.BottomRight, 0d, limit);
        var bottomLeft = (float)Math.Clamp(radius.BottomLeft, 0d, limit);

        using var builder = new CanvasPathBuilder(device);

        builder.BeginFigure(topLeft, 0);
        builder.AddLine(size.X - topRight, 0);
        Corner(builder, new Vector2(size.X, topRight), topRight);
        builder.AddLine(size.X, size.Y - bottomRight);
        Corner(builder, new Vector2(size.X - bottomRight, size.Y), bottomRight);
        builder.AddLine(bottomLeft, size.Y);
        Corner(builder, new Vector2(0, size.Y - bottomLeft), bottomLeft);
        builder.AddLine(0, topLeft);
        Corner(builder, new Vector2(topLeft, 0), topLeft);
        builder.EndFigure(CanvasFigureLoop.Closed);

        return CanvasGeometry.CreatePath(builder);
    }

    private static void Corner(CanvasPathBuilder builder, Vector2 to, float radius)
    {
        if (radius <= 0)
        {
            builder.AddLine(to);
            return;
        }

        builder.AddArc(to, radius, radius, 0f, CanvasSweepDirection.Clockwise, CanvasArcSize.Small);
    }
}
