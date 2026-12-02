using System;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using Windows.Foundation;
using Windows.UI;

namespace Glisse;

/// <summary>
/// The material, and nothing else: a layout element whose only job is to draw
/// the glass effect graph behind whatever is stacked on top of it.
/// </summary>
/// <remarks>
/// <para>
/// Keeping the material in its own element is what makes the rim light work. A
/// visual attached with ElementCompositionPreview.SetElementChildVisual draws
/// *above* its host's own background and border, so a single element cannot
/// both sample a backdrop and draw a lit rim over it. Every Glisse control
/// template is therefore a three-layer stack: a GlassLayer for the backdrop, a
/// Border for the lit rim over it, then the content.
/// </para>
/// <para>
/// This element is public because control templates outside the library need to
/// reach it, but it carries no Glisse API of its own - use the Glass control
/// for that.
/// </para>
/// </remarks>
public sealed partial class GlassLayer : FrameworkElement
{
    private SpriteVisual? _visual;
    private CompositionBrush? _brush;
    private CompositionVisualSurface? _capture;
    private FrameworkElement? _captured;
    private Vector2 _builtForSize = Vector2.Zero;
    private bool _loaded;

    public GlassLayer()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        SizeChanged += OnSizeChanged;
        ActualThemeChanged += OnActualThemeChanged;

        // A lens shows the part of the backdrop it happens to be over, so it
        // has to be told whenever it moves. Layout covers the page settling;
        // the viewport covers scrolling, which never touches layout.
        LayoutUpdated += OnLayoutUpdated;
        EffectiveViewportChanged += OnViewportChanged;

        IsHitTestVisible = false;
    }

    /// <summary>
    /// Asks for nothing. The layer is decoration: it takes whatever rectangle
    /// the template's panel hands it and paints inside that.
    /// </summary>
    /// <remarks>
    /// Both layout methods are overridden without calling the base, which is
    /// deliberate. A bare FrameworkElement's own MeasureOverride rejects an
    /// unbounded available size, and this element sits inside scrolling
    /// templates where exactly that is what arrives - a ScrollViewer measures
    /// its content with an infinite height. Answering 0x0 is both correct and
    /// the only safe reply.
    /// </remarks>
    protected override Size MeasureOverride(Size availableSize)
    {
        return new Size(0, 0);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        return finalSize;
    }

    public static readonly DependencyProperty VariantProperty = DependencyProperty.Register(
        nameof(Variant),
        typeof(GlassVariant),
        typeof(GlassLayer),
        new PropertyMetadata(GlassVariant.Control, OnRecipeChanged));

    /// <summary>Which kind of glass this is. Mirrors the web library's variant prop.</summary>
    public GlassVariant Variant
    {
        get => (GlassVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    public static readonly DependencyProperty TintProperty = DependencyProperty.Register(
        nameof(Tint),
        typeof(Color),
        typeof(GlassLayer),
        new PropertyMetadata(Color.FromArgb(0, 255, 255, 255), OnRecipeChanged));

    /// <summary>The glass's own colour, alpha included. Mirrors --lg-glass.</summary>
    public Color Tint
    {
        get => (Color)GetValue(TintProperty);
        set => SetValue(TintProperty, value);
    }

    public static readonly DependencyProperty BlurAmountProperty = DependencyProperty.Register(
        nameof(BlurAmount),
        typeof(double),
        typeof(GlassLayer),
        new PropertyMetadata(20d, OnRecipeChanged));

    /// <summary>How far the glass frosts its backdrop, in px. Mirrors --lg-blur.</summary>
    public double BlurAmount
    {
        get => (double)GetValue(BlurAmountProperty);
        set => SetValue(BlurAmountProperty, value);
    }

    public static readonly DependencyProperty SaturationProperty = DependencyProperty.Register(
        nameof(Saturation),
        typeof(double),
        typeof(GlassLayer),
        new PropertyMetadata(1d, OnRecipeChanged));

    /// <summary>
    /// How much the glass deepens the colour it passes. 1 keeps the variant's
    /// own value; this is a multiplier on top of it.
    /// </summary>
    public double Saturation
    {
        get => (double)GetValue(SaturationProperty);
        set => SetValue(SaturationProperty, value);
    }

    public static readonly DependencyProperty ZoomProperty = DependencyProperty.Register(
        nameof(Zoom),
        typeof(double),
        typeof(GlassLayer),
        new PropertyMetadata(1d, OnRecipeChanged));

    /// <summary>
    /// How much the glass magnifies its backdrop about its centre. Mirrors
    /// --lg-glass-zoom; above 1 the surface reads as a lens.
    /// </summary>
    public double Zoom
    {
        get => (double)GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    public static readonly DependencyProperty CornerRadiusProperty = DependencyProperty.Register(
        nameof(CornerRadius),
        typeof(CornerRadius),
        typeof(GlassLayer),
        new PropertyMetadata(default(CornerRadius), OnShapeChanged));

    /// <summary>
    /// The glass's shape. Glisse reads a surface's shape from its corner radius
    /// and bends the rim to match; so does this.
    /// </summary>
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    private static void OnRecipeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((GlassLayer)sender).Rebuild();
    }

    private static void OnShapeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((GlassLayer)sender).UpdateClip();
    }

    /// <summary>
    /// Deepens or lifts the frost without rebuilding the graph - used by press
    /// feedback, where the glass thickens under a finger.
    /// </summary>
    internal void AnimateBlur(float target, float dampingRatio, TimeSpan period)
    {
        if (_brush is null || _visual is null)
        {
            return;
        }

        if (!SystemPreferences.AnimationsEnabled)
        {
            _brush.Properties.InsertScalar(GlassBrushFactory.BlurAmountProperty, target);
            return;
        }

        var animation = Springs.Scalar(_visual.Compositor, target, dampingRatio, period);
        _brush.Properties.StartAnimation(GlassBrushFactory.BlurAmountProperty, animation);
    }

    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        _loaded = true;
        Rebuild();
    }

    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        _loaded = false;
        Release();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs args)
    {
        var size = CurrentSize();

        // A lens bakes its surface size into the zoom matrix, so a resize means
        // a new graph. Everything else only needs a new clip.
        if (NeedsRebuildForSize(size))
        {
            Rebuild();
            return;
        }

        UpdateClip();
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        Rebuild();
    }

    private void OnLayoutUpdated(object? sender, object args)
    {
        AimLens();
    }

    private void OnViewportChanged(FrameworkElement sender, EffectiveViewportChangedEventArgs args)
    {
        AimLens();
    }

    private bool WantsLens => Zoom is > 1.0001d or < 0.9999d;

    private bool NeedsRebuildForSize(Vector2 size)
    {
        if (!WantsLens)
        {
            return false;
        }

        return MathF.Abs(size.X - _builtForSize.X) > 0.5f
            || MathF.Abs(size.Y - _builtForSize.Y) > 0.5f;
    }

    private Vector2 CurrentSize()
    {
        return new Vector2((float)ActualWidth, (float)ActualHeight);
    }

    private void Rebuild()
    {
        if (!_loaded)
        {
            return;
        }

        var size = CurrentSize();
        var compositor = ElementCompositionPreview.GetElementVisual(this).Compositor;

        var recipe = new GlassBrushFactory.Recipe(
            Variant,
            Tint,
            (float)Math.Max(0d, BlurAmount),
            (float)Math.Max(0d, Saturation));

        // The old capture outlives the old brush by a line or two: disposing it
        // while a live brush still samples it would leave a frame drawing from
        // a closed surface.
        var previousCapture = _capture;
        _capture = null;
        _captured = null;

        var brush = GlassBrushFactory.Create(compositor, recipe, () => Backdrop(compositor, size));

        _visual ??= CreateVisual(compositor);

        var previous = _brush;
        _brush = brush;
        _visual.Brush = brush;
        _builtForSize = size;
        previous?.Dispose();
        previousCapture?.Dispose();

        UpdateClip();
    }

    /// <summary>
    /// The pixels this glass samples: the live backdrop for ordinary glass, a
    /// scaled capture of the marked backdrop element for a lens.
    /// </summary>
    /// <remarks>
    /// The capture is the only way to magnify. A backdrop brush is sampled
    /// against the screen's own pixels and the compositor rejects any attempt
    /// to transform it, so scaling the surface that paints with one moves
    /// nothing. Asking a <see cref="CompositionVisualSurface"/> for a region
    /// of <c>size / zoom</c> and letting the surface brush stretch it to
    /// <c>size</c> is genuine magnification: the ruling behind the glass grows
    /// with it.
    /// </remarks>
    private CompositionBrush Backdrop(Compositor compositor, Vector2 size)
    {
        if (!WantsLens || size.X <= 0 || size.Y <= 0)
        {
            return compositor.CreateBackdropBrush();
        }

        var source = GlassBackdrop.For(this);

        if (source is null)
        {
            // Nothing is marked, so there is nothing to magnify. The glass is
            // still glass; it simply does not lens.
            return compositor.CreateBackdropBrush();
        }

        var capture = compositor.CreateVisualSurface();
        capture.SourceVisual = ElementCompositionPreview.GetElementVisual(source);

        _capture = capture;
        _captured = source;
        AimLens();

        var brush = compositor.CreateSurfaceBrush(capture);
        brush.Stretch = CompositionStretch.Fill;
        return brush;
    }

    /// <summary>
    /// Points the capture at the slice of backdrop this glass currently sits
    /// over: a window of <c>size / zoom</c> about the glass's own centre.
    /// </summary>
    private void AimLens()
    {
        if (_capture is null || _captured is null)
        {
            return;
        }

        var size = CurrentSize();
        var zoom = (float)Math.Max(0.01d, Zoom);

        if (size.X <= 0 || size.Y <= 0)
        {
            return;
        }

        Point corner;

        try
        {
            corner = TransformToVisual(_captured).TransformPoint(new Point(0, 0));
        }
        catch (Exception)
        {
            // The two are not in the same tree yet; the next layout will ask
            // again.
            return;
        }

        var window = size / zoom;
        var centre = new Vector2((float)corner.X + (size.X / 2f), (float)corner.Y + (size.Y / 2f));

        _capture.SourceSize = window;
        _capture.SourceOffset = centre - (window / 2f);
    }

    private SpriteVisual CreateVisual(Compositor compositor)
    {
        var visual = compositor.CreateSpriteVisual();

        // Track the host's size in the compositor rather than on the UI thread,
        // so a resize never shows a one-frame gap at the glass's edge.
        var host = ElementCompositionPreview.GetElementVisual(this);
        var bind = compositor.CreateExpressionAnimation("host.Size");
        bind.SetReferenceParameter("host", host);
        visual.StartAnimation("Size", bind);

        ElementCompositionPreview.SetElementChildVisual(this, visual);
        return visual;
    }

    private void UpdateClip()
    {
        if (_visual is null)
        {
            return;
        }

        _visual.Clip = ClipGeometry.Create(_visual.Compositor, CurrentSize(), CornerRadius);
    }

    private void Release()
    {
        if (_visual is not null)
        {
            ElementCompositionPreview.SetElementChildVisual(this, null);
            _visual.Dispose();
            _visual = null;
        }

        _brush?.Dispose();
        _brush = null;
        _builtForSize = Vector2.Zero;
        ReleaseCapture();
    }

    private void ReleaseCapture()
    {
        _capture?.Dispose();
        _capture = null;
        _captured = null;
    }
}
