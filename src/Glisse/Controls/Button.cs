using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;

namespace Glisse.Controls;

/// <summary>How a <see cref="Button"/> is made.</summary>
public enum ButtonVariant
{
    /// <summary>Clear glass. The default.</summary>
    Glass,

    /// <summary>Filled with the accent colour, for the primary action.</summary>
    Filled,
}

/// <summary>
/// A button of glass, or filled with the accent colour for the primary action.
/// </summary>
/// <remarks>
/// <para>
/// An icon with no content makes the button a circle; give it an
/// <c>AutomationProperties.Name</c> so it still has a name.
/// </para>
/// <para>
/// Several buttons that belong on one piece of glass are a <see cref="Toolbar"/>
/// group, not a <see cref="Glass"/> wrapped around buttons.
/// </para>
/// <para>
/// It derives from the platform's own button, not from the bare
/// <c>ButtonBase</c>, for one reason: that is what gives it the platform's
/// automation peer. A screen reader then announces it as a button and can
/// press it, with nothing here to keep in step.
/// </para>
/// </remarks>
public partial class Button : Microsoft.UI.Xaml.Controls.Button
{
    private const string MaterialPartName = "PART_Material";
    private const string IconPresenterPartName = "PART_IconPresenter";
    private const string ContentPresenterPartName = "PART_ContentPresenter";
    private const string SpinnerPartName = "PART_Spinner";
    private const string FillPartName = "PART_Fill";

    private GlassLayer? _material;
    private PressInteraction? _press;

    public Button()
    {
        DefaultStyleKey = typeof(Button);

        // The label and fill colours are resolved in code, so they are
        // resolved again whenever the theme they were read in stops being the
        // theme the button is drawn in.
        Loaded += (_, _) =>
        {
            ApplyMetrics();
            ApplyBrushes();
        };
        ActualThemeChanged += (_, _) => ApplyBrushes();
    }

    public static readonly DependencyProperty VariantProperty = DependencyProperty.Register(
        nameof(Variant),
        typeof(ButtonVariant),
        typeof(Button),
        new PropertyMetadata(ButtonVariant.Glass, OnAppearanceChanged));

    /// <summary>Clear glass, or filled with the accent colour.</summary>
    public ButtonVariant Variant
    {
        get => (ButtonVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(object),
        typeof(Button),
        new PropertyMetadata(null, OnAppearanceChanged));

    /// <summary>
    /// Shown before the label. Alone, the button is a circle.
    /// </summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public static readonly DependencyProperty IsDestructiveProperty = DependencyProperty.Register(
        nameof(IsDestructive),
        typeof(bool),
        typeof(Button),
        new PropertyMetadata(false, OnAppearanceChanged));

    /// <summary>An action that deletes, or that cannot be undone.</summary>
    public bool IsDestructive
    {
        get => (bool)GetValue(IsDestructiveProperty);
        set => SetValue(IsDestructiveProperty, value);
    }

    public static readonly DependencyProperty TintProperty = DependencyProperty.Register(
        nameof(Tint),
        typeof(Brush),
        typeof(Button),
        new PropertyMetadata(null, OnAppearanceChanged));

    /// <summary>
    /// A glass button's label colour, or a filled button's fill.
    /// </summary>
    public Brush? Tint
    {
        get => (Brush?)GetValue(TintProperty);
        set => SetValue(TintProperty, value);
    }

    public static readonly DependencyProperty IsLoadingProperty = DependencyProperty.Register(
        nameof(IsLoading),
        typeof(bool),
        typeof(Button),
        new PropertyMetadata(false, OnLoadingChanged));

    /// <summary>
    /// A <see cref="Spinner"/> takes the icon's place, and the button takes no
    /// presses.
    /// </summary>
    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size),
        typeof(GlisseSize),
        typeof(Button),
        new PropertyMetadata(GlisseSize.Inherit, OnSizeChanged));

    /// <summary>
    /// 28 / 32 / 40 px. Left as <see cref="GlisseSize.Inherit"/>, the size of
    /// the <see cref="Modal"/> it is in, or medium.
    /// </summary>
    public GlisseSize Size
    {
        get => (GlisseSize)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>
    /// True when the button is an icon on its own, and therefore a circle.
    /// </summary>
    public bool IsIconOnly => Icon is not null && Content is null;

    private static void OnAppearanceChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var button = (Button)sender;
        button.ApplyMetrics();
        button.UpdateStates();
    }

    private static void OnSizeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((Button)sender).ApplyMetrics();
    }

    private static void OnLoadingChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var button = (Button)sender;

        if (button._press is not null)
        {
            button._press.IsEnabled = !button.IsLoading;
        }

        button.UpdateHitTesting();
        button.UpdateStates();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _press?.Dispose();

        _material = GetTemplateChild(MaterialPartName) as GlassLayer;
        _press = new PressInteraction(this, _material)
        {
            Stretch = ThemeTokens.PressStretch(this),
            IsEnabled = !IsLoading,
        };

        ApplyMetrics();
        UpdateHitTesting();
        UpdateStates();
    }

    /// <summary>
    /// Sets the height, padding and corner radius the current size calls for.
    /// An icon-only button is squared off first so its radius makes a circle.
    /// </summary>
    private void ApplyMetrics()
    {
        var metrics = SizeMetrics.Resolve(this, Size);

        Height = metrics.Height;
        MinHeight = metrics.Height;
        FontSize = metrics.FontSize;

        if (IsIconOnly)
        {
            Width = metrics.Height;
            Padding = new Thickness(0);
            CornerRadius = new CornerRadius(metrics.Height / 2d);
        }
        else
        {
            Width = double.NaN;
            Padding = metrics.Padding;
            CornerRadius = metrics.CornerRadius;
        }

        if (GetTemplateChild(IconPresenterPartName) is FrameworkElement iconPresenter)
        {
            // With no icon the presenter must take no room at all, or every
            // label sits off-centre by one icon's width plus the gap.
            if (Icon is null)
            {
                iconPresenter.Visibility = Visibility.Collapsed;
            }
            else
            {
                iconPresenter.Visibility = Visibility.Visible;
                iconPresenter.Width = metrics.IconSize;
                iconPresenter.Height = metrics.IconSize;
                iconPresenter.Margin = IsIconOnly
                    ? new Thickness(0)
                    : new Thickness(0, 0, metrics.Gap, 0);
            }
        }

        if (GetTemplateChild(SpinnerPartName) is Spinner spinner)
        {
            spinner.Size = metrics == SizeMetrics.Large ? GlisseSize.Medium : GlisseSize.Small;

            // The spinner stands where the icon would, so it keeps the same
            // gap to the label - and none when there is no label to clear.
            spinner.Margin = IsIconOnly
                ? new Thickness(0)
                : new Thickness(0, 0, metrics.Gap, 0);
        }
    }

    private void UpdateStates()
    {
        VisualStateManager.GoToState(
            this,
            Variant == ButtonVariant.Filled ? "Filled" : "GlassVariant",
            true);

        VisualStateManager.GoToState(this, IsLoading ? "Loading" : "NotLoading", true);
        VisualStateManager.GoToState(this, IsIconOnly ? "IconOnly" : "WithLabel", true);

        ApplyBrushes();
    }

    /// <summary>
    /// Works out the fill and the label colour.
    /// </summary>
    /// <remarks>
    /// Three inputs decide two brushes: the variant, whether the action is
    /// destructive, and an explicit tint - which means a filled button's fill
    /// but a glass button's label. That is four combinations per brush, which
    /// is more than visual states express without repeating every colour, so it
    /// is resolved here instead.
    /// </remarks>
    private void ApplyBrushes()
    {
        var accent = IsDestructive
            ? ThemeTokens.Brush(this, "GlisseDestructiveBrush")
            : ThemeTokens.Brush(this, "GlisseFillBrush");

        if (Variant == ButtonVariant.Filled)
        {
            if (GetTemplateChild(FillPartName) is Border fill)
            {
                fill.Background = Tint ?? accent;
                fill.Opacity = 1;
            }

            Foreground = ThemeTokens.Brush(this, "GlisseOnFillBrush") ?? Foreground;
            return;
        }

        if (GetTemplateChild(FillPartName) is Border glassFill)
        {
            glassFill.Opacity = 0;
        }

        // A glass button carries its colour in the label, not the surface.
        Foreground = Tint
            ?? (IsDestructive ? accent : ThemeTokens.Brush(this, "GlisseForegroundBrush"))
            ?? Foreground;
    }

    protected override void OnPointerExited(Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        _press?.Settle();
    }

    /// <summary>
    /// A loading button takes no presses, but it is not disabled - it keeps its
    /// full contrast and its label. WinUI's ButtonBase has no cancellable click
    /// to intercept, so the press is stopped before it starts by taking the
    /// button out of hit testing.
    /// </summary>
    private void UpdateHitTesting()
    {
        IsHitTestVisible = !IsLoading;
    }
}
