using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Glisse;

/// <summary>
/// The plumbing shared by every overlay: the popup that covers the window, the
/// scrim behind the card, Escape, and the click outside.
/// </summary>
/// <remarks>
/// <para>
/// Dialog, Modal and Sheet each put a <see cref="Popup"/> at the root of their
/// own template, so the control can be declared inline in a page and still
/// render above everything, unconstrained by any ancestor's clipping. What they
/// do not each need to write again is sizing that popup to the window, dimming
/// the page behind it, closing on Escape or a press on the scrim, and keeping
/// count of how deep the stack is.
/// </para>
/// <para>
/// Opening and closing are left to each control, because they differ: a dialog
/// grows, a sheet slides.
/// </para>
/// </remarks>
internal sealed class OverlayController
{
    private readonly FrameworkElement _owner;

    private Popup? _popup;
    private FrameworkElement? _root;
    private UIElement? _scrim;
    private XamlRoot? _trackedRoot;
    private UIElement? _restoreFocusTo;

    internal OverlayController(FrameworkElement owner)
    {
        _owner = owner;
    }

    /// <summary>
    /// How many overlays are open. An overlay that opens over another darkens
    /// its scrim and frosts its glass harder, as the web library's
    /// <c>data-over</c> does.
    /// </summary>
    internal static int Depth { get; private set; }

    /// <summary>Raised when the overlay is asked to close from the outside.</summary>
    internal event EventHandler? DismissRequested;

    /// <summary>Set false to ignore Escape and presses on the scrim.</summary>
    internal bool IsDismissible { get; set; } = true;

    internal bool IsOpen => _popup?.IsOpen == true;

    /// <summary>
    /// Hands the controller the parts it manages. Call from
    /// <c>OnApplyTemplate</c>; passing nulls detaches the previous ones.
    /// </summary>
    internal void Attach(Popup? popup, FrameworkElement? root, UIElement? scrim)
    {
        Detach();

        _popup = popup;
        _root = root;
        _scrim = scrim;

        if (_popup is not null)
        {
            _popup.ShouldConstrainToRootBounds = false;
            // Light dismiss would close on any outside press, including one on
            // another overlay above this one. The scrim handles it instead.
            _popup.IsLightDismissEnabled = false;
        }

        if (_root is not null)
        {
            _root.KeyDown += OnRootKeyDown;
        }

        if (_scrim is not null)
        {
            _scrim.Tapped += OnScrimTapped;
        }
    }

    private void Detach()
    {
        if (_root is not null)
        {
            _root.KeyDown -= OnRootKeyDown;
        }

        if (_scrim is not null)
        {
            _scrim.Tapped -= OnScrimTapped;
        }

        StopTrackingSize();
        _popup = null;
        _root = null;
        _scrim = null;
    }

    /// <summary>
    /// Shows the popup, sizes it to the window, and keeps it there. Returns
    /// false when there is nothing to show into yet.
    /// </summary>
    internal bool Open()
    {
        if (_popup is null || _root is null)
        {
            return false;
        }

        var xamlRoot = _owner.XamlRoot;

        if (xamlRoot is null)
        {
            return false;
        }

        _popup.XamlRoot = xamlRoot;
        StartTrackingSize(xamlRoot);
        Resize();

        if (!_popup.IsOpen)
        {
            Depth++;
            _restoreFocusTo = FocusManager.GetFocusedElement(xamlRoot) as UIElement;
            _popup.IsOpen = true;
        }

        // The overlay has to hold focus, or Escape and the arrow keys go to
        // whatever the page had focused behind it.
        _root.Focus(FocusState.Programmatic);
        return true;
    }

    /// <summary>
    /// Takes the popup down and gives focus back to whatever opened it. Call
    /// once the closing animation has finished.
    /// </summary>
    internal void Close()
    {
        if (_popup is null || !_popup.IsOpen)
        {
            return;
        }

        _popup.IsOpen = false;
        Depth = Math.Max(0, Depth - 1);
        StopTrackingSize();

        _restoreFocusTo?.Focus(FocusState.Programmatic);
        _restoreFocusTo = null;
    }

    /// <summary>Whether anything else is open underneath this overlay.</summary>
    internal bool IsOverAnother { get; private set; }

    /// <summary>
    /// Reads the stack depth before this overlay joins it. Call just before
    /// <see cref="Open"/>.
    /// </summary>
    internal void NoteStackPosition()
    {
        IsOverAnother = Depth > 0;
    }

    private void StartTrackingSize(XamlRoot xamlRoot)
    {
        if (ReferenceEquals(_trackedRoot, xamlRoot))
        {
            return;
        }

        StopTrackingSize();
        _trackedRoot = xamlRoot;
        _trackedRoot.Changed += OnXamlRootChanged;
    }

    private void StopTrackingSize()
    {
        if (_trackedRoot is not null)
        {
            _trackedRoot.Changed -= OnXamlRootChanged;
            _trackedRoot = null;
        }
    }

    private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
    {
        Resize();
    }

    /// <summary>
    /// The popup's child has no layout slot of its own, so the covering grid is
    /// given the window's size outright.
    /// </summary>
    internal void Resize()
    {
        if (_root is null || _owner.XamlRoot is null)
        {
            return;
        }

        var size = _owner.XamlRoot.Size;
        _root.Width = size.Width;
        _root.Height = size.Height;
    }

    /// <summary>The window's size, or zero when there is no window yet.</summary>
    internal Windows.Foundation.Size WindowSize =>
        _owner.XamlRoot?.Size ?? new Windows.Foundation.Size(0, 0);

    private void OnRootKeyDown(object sender, KeyRoutedEventArgs args)
    {
        if (args.Key != VirtualKey.Escape)
        {
            return;
        }

        // Handled either way: Escape belongs to the topmost overlay, and a
        // dialog that refuses to be dismissed should not let it through to one
        // underneath.
        args.Handled = true;

        if (IsDismissible)
        {
            DismissRequested?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnScrimTapped(object sender, TappedRoutedEventArgs args)
    {
        args.Handled = true;

        if (IsDismissible)
        {
            DismissRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
