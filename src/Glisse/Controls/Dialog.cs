using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Hosting;

namespace Glisse.Controls;

/// <summary>
/// A small glass card that asks something and waits: a confirmation, a warning,
/// a choice between two or three actions.
/// </summary>
/// <remarks>
/// <para>
/// Declare it inline, anywhere in a page, and open it by setting
/// <see cref="IsOpen"/>. The card itself is not laid out in the page: the
/// template's root is a popup, so nothing an ancestor does to clipping or
/// z-order can cut the dialog off.
/// </para>
/// <para>
/// For anything longer than a question - a form, a list, a document - reach for
/// <see cref="Modal"/>, which is wider, scrolls, and can carry a header and a
/// footer.
/// </para>
/// </remarks>
public partial class Dialog : ContentControl
{
    private const string PopupPartName = "PART_Popup";
    private const string RootPartName = "PART_Root";
    private const string ScrimPartName = "PART_Scrim";
    private const string CardPartName = "PART_Card";
    private const string ActionsPartName = "PART_Actions";

    /// <summary>Three or more actions no longer fit side by side.</summary>
    private const int StackActionsFrom = 3;

    private const float ClosedScale = 0.92f;

    private readonly OverlayController _overlay;

    private Popup? _popup;
    private FrameworkElement? _root;
    private FrameworkElement? _card;
    private UIElement? _scrim;
    private Panel? _actionsPanel;
    private bool _closing;

    public Dialog()
    {
        DefaultStyleKey = typeof(Dialog);

        Actions = new ObservableCollection<FrameworkElement>();
        Actions.CollectionChanged += OnActionsChanged;

        _overlay = new OverlayController(this);
        _overlay.DismissRequested += (_, _) => RequestClose();
    }

    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
        nameof(IsOpen),
        typeof(bool),
        typeof(Dialog),
        new PropertyMetadata(false, OnIsOpenChanged));

    /// <summary>Whether the dialog is showing. Set it to open or close.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(object),
        typeof(Dialog),
        new PropertyMetadata(null, OnChromeChanged));

    /// <summary>The question, in bold at the top. Also names the dialog.</summary>
    public object? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        nameof(Description),
        typeof(object),
        typeof(Dialog),
        new PropertyMetadata(null, OnChromeChanged));

    /// <summary>The detail under the title. Also describes the dialog.</summary>
    public object? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public static readonly DependencyProperty ActionsProperty = DependencyProperty.Register(
        nameof(Actions),
        typeof(ObservableCollection<FrameworkElement>),
        typeof(Dialog),
        new PropertyMetadata(null));

    /// <summary>
    /// The buttons along the bottom. Two sit side by side; three or more stack,
    /// as they do on iOS, because three capsules in a row stop being readable.
    /// </summary>
    public ObservableCollection<FrameworkElement> Actions
    {
        get => (ObservableCollection<FrameworkElement>)GetValue(ActionsProperty);
        set => SetValue(ActionsProperty, value);
    }

    public static readonly DependencyProperty IsDismissibleProperty = DependencyProperty.Register(
        nameof(IsDismissible),
        typeof(bool),
        typeof(Dialog),
        new PropertyMetadata(true, OnIsDismissibleChanged));

    /// <summary>
    /// Set false and neither Escape nor a press outside will close it: the
    /// dialog becomes an alert that has to be answered. It is then announced as
    /// an alert rather than as an ordinary dialog.
    /// </summary>
    public bool IsDismissible
    {
        get => (bool)GetValue(IsDismissibleProperty);
        set => SetValue(IsDismissibleProperty, value);
    }

    /// <summary>
    /// Raised when the dialog is asked to close from the outside - Escape, or a
    /// press on the scrim. Handle it to veto; otherwise
    /// <see cref="IsOpen"/> is cleared for you.
    /// </summary>
    public event EventHandler<DialogClosingEventArgs>? Closing;

    /// <summary>Raised once the dialog has finished closing.</summary>
    public event EventHandler? Closed;

    private static void OnIsOpenChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var dialog = (Dialog)sender;

        if ((bool)args.NewValue)
        {
            dialog.Show();
        }
        else
        {
            dialog.Hide();
        }
    }

    private static void OnIsDismissibleChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var dialog = (Dialog)sender;
        dialog._overlay.IsDismissible = (bool)args.NewValue;
    }

    private static void OnChromeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((Dialog)sender).UpdateChrome();
    }

    private void OnActionsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        FillActions();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _popup = GetTemplateChild(PopupPartName) as Popup;
        _root = GetTemplateChild(RootPartName) as FrameworkElement;
        _card = GetTemplateChild(CardPartName) as FrameworkElement;
        _scrim = GetTemplateChild(ScrimPartName) as UIElement;
        _actionsPanel = GetTemplateChild(ActionsPartName) as Panel;

        _overlay.Attach(_popup, _root, _scrim);
        _overlay.IsDismissible = IsDismissible;

        FillActions();
        UpdateChrome();

        if (IsOpen)
        {
            Show();
        }
    }

    private void UpdateChrome()
    {
        VisualStateManager.GoToState(this, Title is null ? "NoTitle" : "WithTitle", true);
        VisualStateManager.GoToState(this, Description is null ? "NoDescription" : "WithDescription", true);
        VisualStateManager.GoToState(this, Actions.Count == 0 ? "NoActions" : "WithActions", true);
    }

    /// <summary>
    /// The actions are moved into the template rather than presented, so the
    /// panel can lay two out in a row of equal halves and three in a column -
    /// which a presenter could not decide for itself.
    /// </summary>
    private void FillActions()
    {
        if (_actionsPanel is not Grid grid)
        {
            return;
        }

        grid.Children.Clear();
        grid.ColumnDefinitions.Clear();
        grid.RowDefinitions.Clear();

        var stacked = Actions.Count >= StackActionsFrom;

        for (var i = 0; i < Actions.Count; i++)
        {
            var action = Actions[i];
            action.HorizontalAlignment = HorizontalAlignment.Stretch;

            if (stacked)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                Grid.SetRow(action, i);
            }
            else
            {
                grid.ColumnDefinitions.Add(
                    new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                Grid.SetColumn(action, i);
            }

            grid.Children.Add(action);
        }

        UpdateChrome();
    }

    private void Show()
    {
        _closing = false;
        _overlay.NoteStackPosition();

        if (!_overlay.Open())
        {
            // No window yet: OnApplyTemplate or the next Loaded will open it.
            return;
        }

        VisualStateManager.GoToState(this, _overlay.IsOverAnother ? "Stacked" : "Alone", false);
        Animate(opening: true);
    }

    private void Hide()
    {
        if (!_overlay.IsOpen || _closing)
        {
            return;
        }

        _closing = true;
        Animate(opening: false);
    }

    /// <summary>
    /// Grows the card out of nothing and dims the page with it, or does the
    /// reverse and then takes the popup down.
    /// </summary>
    private void Animate(bool opening)
    {
        if (_card is null)
        {
            Settle(opening);
            return;
        }

        OverlayAnimation.Grow(_card, _scrim, opening, ClosedScale, () => Settle(false));
    }

    private void Settle(bool opening)
    {
        if (opening)
        {
            return;
        }

        _closing = false;
        _overlay.Close();
        Closed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Asked to close from the outside. The <see cref="Closing"/> handler gets
    /// the last word.
    /// </summary>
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

    /// <summary>Closes the dialog without asking the <see cref="Closing"/> handler.</summary>
    public void Close()
    {
        IsOpen = false;
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new DialogAutomationPeer(this);
    }

    private sealed partial class DialogAutomationPeer : FrameworkElementAutomationPeer
    {
        private readonly Dialog _owner;

        internal DialogAutomationPeer(Dialog owner)
            : base(owner)
        {
            _owner = owner;
        }

        /// <summary>
        /// A dialog that cannot be dismissed is an alert: it has to be
        /// answered, and screen readers should say so.
        /// </summary>
        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return _owner.IsDismissible ? AutomationControlType.Window : AutomationControlType.Pane;
        }

        protected override string GetNameCore()
        {
            var name = base.GetNameCore();

            if (!string.IsNullOrEmpty(name))
            {
                return name;
            }

            return _owner.Title as string ?? string.Empty;
        }

        protected override string GetHelpTextCore()
        {
            var text = base.GetHelpTextCore();
            return string.IsNullOrEmpty(text) ? _owner.Description as string ?? string.Empty : text;
        }
    }
}

/// <summary>Carries the veto for a dialog, modal or sheet that is closing.</summary>
public sealed class DialogClosingEventArgs : EventArgs
{
    /// <summary>Set true to keep it open.</summary>
    public bool Cancel { get; set; }
}
