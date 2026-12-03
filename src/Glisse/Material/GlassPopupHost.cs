using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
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
    private readonly bool _keepsFocusOnAnchor;
    private readonly PointerEventHandler _rootPressed;

    private FrameworkElement? _card;
    private UIElement? _watchedRoot;
    private Rect _openedAgainst;
    private Point? _openedAt;
    private bool _disposed;

    /// <param name="anchor">What the card opens against.</param>
    /// <param name="keepsFocusOnAnchor">
    /// True for a card that is driven from its anchor: a combobox's list, which
    /// must leave the keyboard in the field so typing goes on narrowing it. A
    /// light-dismiss popup takes focus the moment it opens, so such a card is
    /// not one, and this class closes it instead - on a press anywhere else,
    /// when focus leaves the anchor, and when the anchor moves away under it.
    /// </param>
    internal GlassPopupHost(FrameworkElement anchor, bool keepsFocusOnAnchor = false)
    {
        _anchor = anchor;
        _keepsFocusOnAnchor = keepsFocusOnAnchor;
        _rootPressed = OnRootPressed;

        _popup = new Popup
        {
            IsLightDismissEnabled = !keepsFocusOnAnchor,

            // The card stays inside the window. A popup allowed out of the
            // root's bounds is given a window of its own, and glass in a
            // window of its own has nothing behind it to sample: the backdrop
            // brush sees only that window's content, so the card would be a
            // tint laid over an unblurred page, and its shadow would be cut
            // off at the popup window's edge. Open() already flips and clamps
            // the card to fit, which is what keeping it inside needs.
            ShouldConstrainToRootBounds = true,
        };

        _popup.Closed += OnPopupClosed;
        _popup.Opened += OnPopupOpened;
    }

    /// <summary>Raised once the card is on screen and can take the keyboard.</summary>
    internal event EventHandler? Opened;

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

        // A popup made in code has no parent to take a theme from, so it
        // would follow the app's. The card belongs to its trigger: glass that
        // opens out of a dark toolbar is dark.
        _card.RequestedTheme = _anchor.ActualTheme;

        _openedAt = at;
        var cardSize = Place(xamlRoot, at);

        _popup.IsOpen = true;

        if (_keepsFocusOnAnchor)
        {
            Watch(xamlRoot);
        }

        AnimateOpen(cardSize);
    }

    /// <summary>
    /// Places the card again where it is open and its content has changed
    /// size, as a list does while it is being narrowed.
    /// </summary>
    internal void Reflow()
    {
        if (_card is not null && _popup.IsOpen && _anchor.XamlRoot is { } xamlRoot)
        {
            Place(xamlRoot, _openedAt);
        }
    }

    /// <summary>Works out where the card goes, and puts the popup there.</summary>
    /// <returns>The size the card asked for.</returns>
    private Size Place(XamlRoot xamlRoot, Point? at)
    {
        if (_card is null)
        {
            return default;
        }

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
        return cardSize;
    }

    internal void Close()
    {
        _popup.IsOpen = false;
    }

    /// <summary>
    /// Starts looking for the reasons a card that is not light-dismiss should
    /// close.
    /// </summary>
    private void Watch(XamlRoot xamlRoot)
    {
        Unwatch();

        // A press on a row must not take the keyboard out of the field.
        _card!.AllowFocusOnInteraction = false;

        _openedAgainst = AnchorBounds(xamlRoot);
        _watchedRoot = xamlRoot.Content;

        // Handled presses too: a button elsewhere on the page handles its
        // own, and it is still a press somewhere else.
        _watchedRoot?.AddHandler(UIElement.PointerPressedEvent, _rootPressed, true);
        _anchor.LostFocus += OnAnchorLostFocus;
        _anchor.EffectiveViewportChanged += OnAnchorMoved;
    }

    private void Unwatch()
    {
        _watchedRoot?.RemoveHandler(UIElement.PointerPressedEvent, _rootPressed);
        _watchedRoot = null;
        _anchor.LostFocus -= OnAnchorLostFocus;
        _anchor.EffectiveViewportChanged -= OnAnchorMoved;
    }

    private void OnRootPressed(object sender, PointerRoutedEventArgs args)
    {
        var point = args.GetCurrentPoint(_anchor).Position;

        var onAnchor = point.X >= 0 && point.Y >= 0
            && point.X <= _anchor.ActualWidth && point.Y <= _anchor.ActualHeight;

        if (!onAnchor)
        {
            Close();
        }
    }

    private void OnAnchorLostFocus(object sender, RoutedEventArgs args)
    {
        if (_anchor.XamlRoot is not { } xamlRoot)
        {
            Close();
            return;
        }

        // Focus moving between parts of the anchor - from the text to its
        // clear button - is not focus leaving it.
        var focused = FocusManager.GetFocusedElement(xamlRoot) as DependencyObject;

        if (!IsInside(focused, _anchor) && !IsInside(focused, _card))
        {
            Close();
        }
    }

    private void OnAnchorMoved(FrameworkElement sender, EffectiveViewportChangedEventArgs args)
    {
        if (_anchor.XamlRoot is not { } xamlRoot)
        {
            Close();
            return;
        }

        // The page scrolled, or the window changed size: the card would be
        // left hanging where the field used to be.
        var now = AnchorBounds(xamlRoot);

        if (Math.Abs(now.X - _openedAgainst.X) > 1d || Math.Abs(now.Y - _openedAgainst.Y) > 1d)
        {
            Close();
        }
    }

    private static bool IsInside(DependencyObject? element, DependencyObject? ancestor)
    {
        if (ancestor is null)
        {
            return false;
        }

        for (var node = element; node is not null; node = VisualTreeHelper.GetParent(node))
        {
            if (ReferenceEquals(node, ancestor))
            {
                return true;
            }
        }

        return false;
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

    private void OnPopupOpened(object? sender, object args)
    {
        Opened?.Invoke(this, EventArgs.Empty);
    }

    private void OnPopupClosed(object? sender, object args)
    {
        Unwatch();
        Closed?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Unwatch();
        _popup.Closed -= OnPopupClosed;
        _popup.Opened -= OnPopupOpened;
        _popup.IsOpen = false;
        _popup.Child = null;
    }
}
