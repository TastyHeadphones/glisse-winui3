using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace Glisse.Controls;

/// <summary>
/// A wide glass card for work that needs room: a form, a list, a document, a
/// settings pane. It carries a header, a body that scrolls, and a footer.
/// </summary>
/// <remarks>
/// <para>
/// A modal passes its <see cref="Size"/> down to every Glisse control inside
/// that does not set one of its own, so a large modal's buttons, inputs and
/// selects all come out large together. This is the only control in the library
/// that does that, matching the web library.
/// </para>
/// <para>
/// For a question with two or three answers, <see cref="Dialog"/> is smaller
/// and reads better.
/// </para>
/// </remarks>
public partial class Modal : ContentControl, ISizeScope
{
    private const string PopupPartName = "PART_Popup";
    private const string RootPartName = "PART_Root";
    private const string ScrimPartName = "PART_Scrim";
    private const string CardPartName = "PART_Card";
    private const string CloseButtonPartName = "PART_CloseButton";

    private const float ClosedScale = 0.92f;

    private readonly OverlayController _overlay;

    private Popup? _popup;
    private FrameworkElement? _root;
    private FrameworkElement? _card;
    private UIElement? _scrim;
    private ButtonBase? _closeButton;
    private bool _closing;

    public Modal()
    {
        DefaultStyleKey = typeof(Modal);

        _overlay = new OverlayController(this);
        _overlay.DismissRequested += (_, _) => RequestClose();
    }

    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
        nameof(IsOpen),
        typeof(bool),
        typeof(Modal),
        new PropertyMetadata(false, OnIsOpenChanged));

    /// <summary>Whether the modal is showing. Set it to open or close.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(object),
        typeof(Modal),
        new PropertyMetadata(null, OnChromeChanged));

    /// <summary>Centred in the header. Also names the modal.</summary>
    public object? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public static readonly DependencyProperty ActionProperty = DependencyProperty.Register(
        nameof(Action),
        typeof(object),
        typeof(Modal),
        new PropertyMetadata(null, OnChromeChanged));

    /// <summary>
    /// One control in the header's far corner, such as a Done button. The close
    /// button then moves to the near corner so the two do not collide.
    /// </summary>
    public object? Action
    {
        get => GetValue(ActionProperty);
        set => SetValue(ActionProperty, value);
    }

    public static readonly DependencyProperty FooterProperty = DependencyProperty.Register(
        nameof(Footer),
        typeof(object),
        typeof(Modal),
        new PropertyMetadata(null, OnChromeChanged));

    /// <summary>
    /// The strip along the bottom, outside the scrolling body, so its buttons
    /// stay put however far the content runs.
    /// </summary>
    public object? Footer
    {
        get => GetValue(FooterProperty);
        set => SetValue(FooterProperty, value);
    }

    public static readonly DependencyProperty ShowCloseButtonProperty = DependencyProperty.Register(
        nameof(ShowCloseButton),
        typeof(bool),
        typeof(Modal),
        new PropertyMetadata(true, OnChromeChanged));

    /// <summary>On by default, unlike <see cref="Sheet"/>, where it is off.</summary>
    public bool ShowCloseButton
    {
        get => (bool)GetValue(ShowCloseButtonProperty);
        set => SetValue(ShowCloseButtonProperty, value);
    }

    public static readonly DependencyProperty IsDismissibleProperty = DependencyProperty.Register(
        nameof(IsDismissible),
        typeof(bool),
        typeof(Modal),
        new PropertyMetadata(true, OnIsDismissibleChanged));

    /// <summary>
    /// Governs Escape and the press outside only. The close button always
    /// closes, so a modal is never a trap.
    /// </summary>
    public bool IsDismissible
    {
        get => (bool)GetValue(IsDismissibleProperty);
        set => SetValue(IsDismissibleProperty, value);
    }

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size),
        typeof(GlisseSize),
        typeof(Modal),
        new PropertyMetadata(GlisseSize.Inherit));

    /// <summary>
    /// The size every Glisse control inside takes unless it sets its own.
    /// </summary>
    public GlisseSize Size
    {
        get => (GlisseSize)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    GlisseSize ISizeScope.ScopeSize => Size;

    /// <summary>
    /// Raised when the modal is asked to close. Handle it to veto; otherwise
    /// <see cref="IsOpen"/> is cleared for you.
    /// </summary>
    public event EventHandler<DialogClosingEventArgs>? Closing;

    /// <summary>Raised once the modal has finished closing.</summary>
    public event EventHandler? Closed;

    private static void OnIsOpenChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var modal = (Modal)sender;

        if ((bool)args.NewValue)
        {
            modal.Show();
        }
        else
        {
            modal.Hide();
        }
    }

    private static void OnIsDismissibleChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((Modal)sender)._overlay.IsDismissible = (bool)args.NewValue;
    }

    private static void OnChromeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((Modal)sender).UpdateChrome();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_closeButton is not null)
        {
            _closeButton.Click -= OnCloseClick;
        }

        _popup = GetTemplateChild(PopupPartName) as Popup;
        _root = GetTemplateChild(RootPartName) as FrameworkElement;
        _card = GetTemplateChild(CardPartName) as FrameworkElement;
        _scrim = GetTemplateChild(ScrimPartName) as UIElement;
        _closeButton = GetTemplateChild(CloseButtonPartName) as ButtonBase;

        if (_closeButton is not null)
        {
            _closeButton.Click += OnCloseClick;
        }

        _overlay.Attach(_popup, _root, _scrim);
        _overlay.IsDismissible = IsDismissible;

        UpdateChrome();

        if (IsOpen)
        {
            Show();
        }
    }

    private void UpdateChrome()
    {
        var hasHeader = Title is not null || Action is not null || ShowCloseButton;

        VisualStateManager.GoToState(this, hasHeader ? "WithHeader" : "NoHeader", true);
        VisualStateManager.GoToState(this, Footer is null ? "NoFooter" : "WithFooter", true);
        VisualStateManager.GoToState(this, ShowCloseButton ? "CloseShown" : "CloseHidden", true);

        // With an action in the far corner the close button moves to the near
        // one, so the two never share a corner. This is set directly rather
        // than through a visual state because a state setter cannot carry an
        // attached property: it is accepted and then quietly does nothing,
        // leaving the two buttons stacked on top of each other.
        if (_closeButton is not null)
        {
            Grid.SetColumn(_closeButton, Action is null ? 2 : 0);
        }
    }

    private void Show()
    {
        _closing = false;
        _overlay.NoteStackPosition();

        if (!_overlay.Open())
        {
            return;
        }

        VisualStateManager.GoToState(this, _overlay.IsOverAnother ? "Stacked" : "Alone", false);

        if (_card is not null)
        {
            OverlayAnimation.Grow(_card, _scrim, opening: true, ClosedScale, () => { });
        }
    }

    private void Hide()
    {
        if (!_overlay.IsOpen || _closing)
        {
            return;
        }

        _closing = true;

        if (_card is null)
        {
            Settle();
            return;
        }

        OverlayAnimation.Grow(_card, _scrim, opening: false, ClosedScale, Settle);
    }

    private void Settle()
    {
        _closing = false;
        _overlay.Close();
        Closed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The close button always closes, whatever IsDismissible says.</summary>
    private void OnCloseClick(object sender, RoutedEventArgs args)
    {
        IsOpen = false;
    }

    private void RequestClose()
    {
        var args = new DialogClosingEventArgs();
        Closing?.Invoke(this, args);

        if (args.Cancel)
        {
            return;
        }

        IsOpen = false;
    }

    /// <summary>Closes the modal without asking the <see cref="Closing"/> handler.</summary>
    public void Close()
    {
        IsOpen = false;
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ModalAutomationPeer(this);
    }

    private sealed partial class ModalAutomationPeer : FrameworkElementAutomationPeer
    {
        private readonly Modal _owner;

        internal ModalAutomationPeer(Modal owner)
            : base(owner)
        {
            _owner = owner;
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Window;
        }

        protected override string GetNameCore()
        {
            var name = base.GetNameCore();
            return string.IsNullOrEmpty(name) ? _owner.Title as string ?? string.Empty : name;
        }
    }
}
