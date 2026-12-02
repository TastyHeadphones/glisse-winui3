using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Controls;

/// <summary>
/// A view that scrolls under a bar: what passes behind the bar blurs and fades.
/// </summary>
/// <remarks>
/// <para>
/// The bar itself is yours - lay it over the area's top and say how deep it is
/// with <see cref="Bar"/>. This control does two things with that number:
/// pads the scrolling content so nothing starts underneath the bar, and fades
/// the content out as it passes behind it, so text dissolves rather than
/// sliding under a hard edge.
/// </para>
/// <para>
/// The blur comes free: a glass bar laid over this area samples the scrolling
/// content as its backdrop, so what passes behind it is frosted by the bar
/// rather than by anything here.
/// </para>
/// <para>
/// A deviation from the web library, which masks the scroller's own alpha at
/// its edges. WinUI has no equivalent for a composition-backed surface, so the
/// fade is painted as a veil in the theme's own background colour instead.
/// Over a strongly patterned backdrop the difference shows.
/// </para>
/// </remarks>
public partial class ScrollArea : ContentControl
{
    private const string ScrollViewerPartName = "PART_ScrollViewer";
    private const string TopFadePartName = "PART_TopFade";
    private const string BottomFadePartName = "PART_BottomFade";

    private ScrollViewer? _scrollViewer;
    private FrameworkElement? _topFade;
    private FrameworkElement? _bottomFade;

    public ScrollArea()
    {
        DefaultStyleKey = typeof(ScrollArea);
    }

    public static readonly DependencyProperty BarProperty = DependencyProperty.Register(
        nameof(Bar),
        typeof(double),
        typeof(ScrollArea),
        new PropertyMetadata(0d, OnInsetChanged));

    /// <summary>How deep the bar over the area's top is, in px.</summary>
    public double Bar
    {
        get => (double)GetValue(BarProperty);
        set => SetValue(BarProperty, value);
    }

    public static readonly DependencyProperty FootProperty = DependencyProperty.Register(
        nameof(Foot),
        typeof(double),
        typeof(ScrollArea),
        new PropertyMetadata(0d, OnInsetChanged));

    /// <summary>How deep whatever lies over the area's bottom is, in px.</summary>
    public double Foot
    {
        get => (double)GetValue(FootProperty);
        set => SetValue(FootProperty, value);
    }

    private static void OnInsetChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((ScrollArea)sender).ApplyInsets();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_scrollViewer is not null)
        {
            _scrollViewer.ViewChanged -= OnViewChanged;
        }

        _scrollViewer = GetTemplateChild(ScrollViewerPartName) as ScrollViewer;
        _topFade = GetTemplateChild(TopFadePartName) as FrameworkElement;
        _bottomFade = GetTemplateChild(BottomFadePartName) as FrameworkElement;

        if (_scrollViewer is not null)
        {
            _scrollViewer.ViewChanged += OnViewChanged;
        }

        ApplyInsets();
        UpdateFades();
    }

    private void ApplyInsets()
    {
        if (_scrollViewer is not null)
        {
            _scrollViewer.Padding = new Thickness(0, Bar, 0, Foot);
        }

        if (_topFade is not null)
        {
            _topFade.Height = Math.Max(0d, Bar);
        }

        if (_bottomFade is not null)
        {
            _bottomFade.Height = Math.Max(0d, Foot);
        }

        UpdateFades();
    }

    private void OnViewChanged(object? sender, ScrollViewerViewChangedEventArgs args)
    {
        UpdateFades();
    }

    /// <summary>
    /// A fade only earns its place when there is something behind it to hide:
    /// at the very top there is nothing above to dissolve, so it is taken away
    /// rather than left as a permanent haze over the first line.
    /// </summary>
    private void UpdateFades()
    {
        if (_scrollViewer is null)
        {
            return;
        }

        var offset = _scrollViewer.VerticalOffset;
        var remaining = _scrollViewer.ScrollableHeight - offset;

        if (_topFade is not null)
        {
            _topFade.Opacity = Bar > 0 ? Math.Clamp(offset / 24d, 0d, 1d) : 0d;
        }

        if (_bottomFade is not null)
        {
            _bottomFade.Opacity = Foot > 0 ? Math.Clamp(remaining / 24d, 0d, 1d) : 0d;
        }
    }
}
