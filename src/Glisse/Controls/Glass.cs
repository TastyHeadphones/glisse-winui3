using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Glisse.Controls;

/// <summary>
/// The material itself. Every other Glisse control is built on it.
/// </summary>
/// <remarks>
/// <para>
/// Glass takes its shape from <see cref="Control.CornerRadius"/> and bends its
/// rim to match; a circle is a lens. It needs something behind it to be glass
/// at all - over a flat, plain background there is nothing to bend or frost and
/// it reads as a faint outline. Put it over a photo, a video, a map, a colourful
/// gradient, or content that scrolls under it.
/// </para>
/// <para>
/// Unlike the web library, nothing needs marking as a backdrop: the compositor
/// samples whatever is actually behind the element, same-origin rules and CORS
/// included, because there is no document to be cross-origin with.
/// </para>
/// <para>
/// Do not wrap a Glisse control in <see cref="Glass"/> - every one of them is
/// already glass, and nesting stacks a second pane behind it. To group controls
/// on one piece of glass, use <see cref="Toolbar"/>.
/// </para>
/// </remarks>
public partial class Glass : ContentControl
{
    private const string MaterialPartName = "PART_Material";

    private GlassLayer? _material;
    private PressInteraction? _press;
    private bool _isPointerOver;
    private bool _isPressed;

    public Glass()
    {
        DefaultStyleKey = typeof(Glass);

        // The variant's tint is read from the theme in code, so it is read
        // again when the theme the pane is drawn in changes.
        Loaded += (_, _) => ApplyMaterial();
        ActualThemeChanged += (_, _) => ApplyMaterial();
    }

    public static readonly DependencyProperty VariantProperty = DependencyProperty.Register(
        nameof(Variant),
        typeof(GlassVariant),
        typeof(Glass),
        new PropertyMetadata(GlassVariant.Regular, OnMaterialPropertyChanged));

    /// <summary>
    /// <see cref="GlassVariant.Regular"/> frosts its backdrop, so anything on it
    /// reads over anything behind it. <see cref="GlassVariant.Clear"/> lets the
    /// backdrop through, bent at the rim but hardly softened - for use over
    /// pictures and video, with bold content on it. Small body text on clear
    /// glass over a busy photo is unreadable; use Regular for that.
    /// </summary>
    public GlassVariant Variant
    {
        get => (GlassVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    public static readonly DependencyProperty TintProperty = DependencyProperty.Register(
        nameof(Tint),
        typeof(Brush),
        typeof(Glass),
        new PropertyMetadata(null, OnMaterialPropertyChanged));

    /// <summary>
    /// A colour that tints the glass. Left null, the glass uses the theme's own
    /// <c>GlisseGlassColor</c>. The brush's alpha is the glass's density, so a
    /// fully opaque tint gives a solid surface.
    /// </summary>
    public Brush? Tint
    {
        get => (Brush?)GetValue(TintProperty);
        set => SetValue(TintProperty, value);
    }

    public static readonly DependencyProperty IsInteractiveProperty = DependencyProperty.Register(
        nameof(IsInteractive),
        typeof(bool),
        typeof(Glass),
        new PropertyMetadata(false, OnIsInteractiveChanged));

    /// <summary>
    /// Answers a press as a control's glass does: lit under the pointer, grown,
    /// and flexed after a drag. For glass the user presses or drags - a
    /// draggable lens, a tappable card - not for static panels.
    /// </summary>
    public bool IsInteractive
    {
        get => (bool)GetValue(IsInteractiveProperty);
        set => SetValue(IsInteractiveProperty, value);
    }

    public static readonly DependencyProperty BlurAmountProperty = DependencyProperty.Register(
        nameof(BlurAmount),
        typeof(double),
        typeof(Glass),
        new PropertyMetadata(double.NaN, OnMaterialPropertyChanged));

    /// <summary>
    /// How far the glass frosts its backdrop, in px. Mirrors <c>--lg-blur</c>.
    /// Left as NaN, the theme's <c>GlisseBlur</c> is used.
    /// </summary>
    public double BlurAmount
    {
        get => (double)GetValue(BlurAmountProperty);
        set => SetValue(BlurAmountProperty, value);
    }

    public static readonly DependencyProperty ZoomProperty = DependencyProperty.Register(
        nameof(Zoom),
        typeof(double),
        typeof(Glass),
        new PropertyMetadata(1d, OnMaterialPropertyChanged));

    /// <summary>
    /// How much the glass magnifies its backdrop about its centre. Mirrors
    /// <c>--lg-glass-zoom</c>. Above 1, a circular piece of glass reads as a
    /// real lens rather than a frosted disc.
    /// </summary>
    public double Zoom
    {
        get => (double)GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    private static void OnMaterialPropertyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((Glass)sender).ApplyMaterial();
    }

    private static void OnIsInteractiveChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((Glass)sender).UpdateInteractivity();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _press?.Dispose();
        _press = null;

        _material = GetTemplateChild(MaterialPartName) as GlassLayer;

        ApplyMaterial();
        UpdateInteractivity();
        UpdateVisualState();
    }

    private void ApplyMaterial()
    {
        if (_material is null)
        {
            return;
        }

        _material.Variant = Variant;
        _material.Tint = ResolveTint();
        _material.Zoom = Zoom;

        if (!double.IsNaN(BlurAmount))
        {
            _material.BlurAmount = BlurAmount;
        }
    }

    /// <summary>
    /// The explicit tint if there is one, otherwise the variant's own colour
    /// from the active theme. Resolving it here rather than in the template is
    /// what lets <see cref="Tint"/> be a Brush (so XAML accepts "#FF2D55")
    /// while the material layer works in raw colours.
    /// </summary>
    private Color ResolveTint()
    {
        if (Tint is SolidColorBrush explicitTint)
        {
            return explicitTint.Color;
        }

        var key = Variant switch
        {
            GlassVariant.Clear => "GlisseGlassClearColor",
            GlassVariant.Regular => "GlisseGlassRegularColor",
            _ => "GlisseGlassColor",
        };

        return ThemeTokens.Color(this, key, Color.FromArgb(0x40, 0xFF, 0xFF, 0xFF));
    }

    private void UpdateInteractivity()
    {
        if (IsInteractive)
        {
            _press ??= new PressInteraction(this, _material)
            {
                Stretch = ThemeTokens.PressStretch(this),
            };

            IsTabStop = true;
            return;
        }

        _press?.Dispose();
        _press = null;
    }

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        _isPointerOver = true;
        UpdateVisualState();
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        _isPointerOver = false;
        _isPressed = false;
        UpdateVisualState();
    }

    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        base.OnPointerPressed(e);
        _isPressed = true;
        UpdateVisualState();
    }

    protected override void OnPointerReleased(PointerRoutedEventArgs e)
    {
        base.OnPointerReleased(e);
        _isPressed = false;
        UpdateVisualState();
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _isPressed = false;
        UpdateVisualState();
    }

    private void UpdateVisualState()
    {
        if (!IsInteractive)
        {
            VisualStateManager.GoToState(this, "Normal", true);
            return;
        }

        var state = _isPressed
            ? "Pressed"
            : _isPointerOver ? "PointerOver" : "Normal";

        VisualStateManager.GoToState(this, state, true);
    }
}
