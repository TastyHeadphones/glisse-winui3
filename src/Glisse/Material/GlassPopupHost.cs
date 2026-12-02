using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace Glisse;

/// <summary>Which edge of its trigger a popup lines up with.</summary>
public enum PopupAlignment
{
    /// <summary>The leading edge: left in a left-to-right layout.</summary>
    Start,

    /// <summary>The trailing edge. The default, as in the web library.</summary>
    End,
}

/// <summary>
/// Opens a card of glass over the page, anchored to a trigger, and grows it out
/// of that trigger the way iOS does.
/// </summary>
/// <remarks>
/// <para>
/// Menu, ContextMenu, Select and Combobox are all "a glass card that opens
/// against something", so the positioning, light dismiss and open animation
/// live here once.
/// </para>
/// <para>
/// A <see cref="Popup"/> is used rather than a <see cref="Flyout"/> because the
/// card has to grow from a known corner: the transform origin is set to the
/// edge the popup is aligned against, which is what makes it read as unfolding
/// out of the trigger instead of fading in over it.
/// </para>
/// </remarks>
internal sealed class GlassPopupHost : IDisposable
{
    private const float ClosedScale = 0.88f;

    private readonly FrameworkElement _anchor;
    private readonly Popup _popup;

    private FrameworkElement? _card;
    private bool _disposed;

    internal GlassPopupHost(FrameworkElement anchor)
    {
        _anchor = anchor;

        _popup = new Popup
        {
            IsLightDismissEnabled = true,
            // The card has to be able to leave the window's bounds, or a menu
            // near an edge gets clipped instead of flipped.
            ShouldConstrainToRootBounds = false,
        };

        _popup.Closed += OnPopupClosed;
    }

    /// <summary>Raised after the popup closes, however it was dismissed.</summary>
    internal event EventHandler? Closed;

    internal bool IsOpen => _popup.IsOpen;

    /// <summary>The card's content. Set once, before the first open.</summary>
    internal FrameworkElement? Card
    {
        get => _card;
        set
        {
            _card = value;
            _popup.Child = value;
        }
    }

    /// <summary>How far from the trigger the card sits.</summary>
    internal double Gap { get; set; } = 6d;

    internal PopupAlignment Alignment { get; set; } = PopupAlignment.End;

    /// <summary>
    /// Opens against the anchor. <paramref name="at"/> places the card at a
    /// point inside the anchor instead - what a context menu needs.
    /// </summary>
    internal void Open(Point? at = null)
    {
        if (_card is null || _disposed)
        {
            return;
        }

        var xamlRoot = _anchor.XamlRoot;

        if (xamlRoot is null)
        {
            return;
        }

        _popup.XamlRoot = xamlRoot;

        // Measure the card before placing it: its size decides whether it has
        // to flip above the trigger or back from an edge.
        _card.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var cardSize = _card.DesiredSize;

        var anchorBounds = AnchorBounds(xamlRoot);
        var rootSize = xamlRoot.Size;

        double x;
        double y;

        if (at is { } point)
        {
            x = anchorBounds.Left + point.X;
            y = anchorBounds.Top + point.Y;
        }
        else
        {
            x = Alignment == PopupAlignment.End
                ? anchorBounds.Right - cardSize.Width
                : anchorBounds.Left;

            y = anchorBounds.Bottom + Gap;

            // Not enough room below: open upward instead.
            if (y + cardSize.Height > rootSize.Height && anchorBounds.Top - cardSize.Height - Gap >= 0)
            {
                y = anchorBounds.Top - cardSize.Height - Gap;
            }
        }

        // Keep the whole card on screen.
        x = Math.Max(4d, Math.Min(x, rootSize.Width - cardSize.Width - 4d));
        y = Math.Max(4d, Math.Min(y, rootSize.Height - cardSize.Height - 4d));

        _popup.HorizontalOffset = x;
        _popup.VerticalOffset = y;
        _popup.IsOpen = true;

        AnimateOpen(cardSize);
    }

    internal void Close()
    {
        _popup.IsOpen = false;
    }

    /// <summary>The anchor's rectangle in the XamlRoot's coordinates.</summary>
    private Rect AnchorBounds(XamlRoot xamlRoot)
    {
        try
        {
            return _anchor
                .TransformToVisual(xamlRoot.Content)
                .TransformBounds(new Rect(0, 0, _anchor.ActualWidth, _anchor.ActualHeight));
        }
        catch (Exception)
        {
            // The anchor is not in the same tree as the root (it can happen
            // mid-teardown); falling back to the origin still shows the card.
            return new Rect(0, 0, _anchor.ActualWidth, _anchor.ActualHeight);
        }
    }

    /// <summary>
    /// Grows the card out of the trigger: scaled up from the aligned corner
    /// with a spring, so it unfolds rather than appears.
    /// </summary>
    private void AnimateOpen(Size cardSize)
    {
        if (_card is null)
        {
            return;
        }

        var visual = ElementCompositionPreview.GetElementVisual(_card);

        // Grow from the corner nearest the trigger.
        visual.CenterPoint = new Vector3(
            Alignment == PopupAlignment.End ? (float)cardSize.Width : 0f,
            0f,
            0f);

        if (!SystemPreferences.AnimationsEnabled)
        {
            visual.Scale = Vector3.One;
            visual.Opacity = 1f;
            return;
        }

        visual.Scale = new Vector3(ClosedScale, ClosedScale, 1f);
        visual.Opacity = 0f;

        visual.StartAnimation(
            "Scale",
            Springs.Vector3(visual.Compositor, Vector3.One, Springs.ReleaseDamping, Springs.ReleasePeriod));

        var fade = visual.Compositor.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(0f, 0f);
        fade.InsertKeyFrame(1f, 1f);
        fade.Duration = TimeSpan.FromMilliseconds(120);
        visual.StartAnimation("Opacity", fade);
    }

    private void OnPopupClosed(object? sender, object args)
    {
        Closed?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _popup.Closed -= OnPopupClosed;
        _popup.IsOpen = false;
        _popup.Child = null;
    }
}
