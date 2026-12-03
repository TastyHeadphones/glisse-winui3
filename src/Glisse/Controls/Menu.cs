using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Windows.Foundation;

namespace Glisse.Controls;

/// <summary>
/// A button that opens a menu of actions, growing out of the button as on iOS.
/// </summary>
/// <remarks>
/// The menu opens in a popup that is not constrained to the window, so unlike
/// the web library there is no ancestor whose clipping can swallow it.
/// </remarks>
[ContentProperty(Name = nameof(Items))]
public partial class Menu : Control
{
    private const string TriggerPartName = "PART_Trigger";

    private Microsoft.UI.Xaml.Controls.Primitives.ButtonBase? _trigger;
    private GlassPopupHost? _popup;
    private MenuRowPanel? _rows;

    public Menu()
    {
        DefaultStyleKey = typeof(Menu);
        Items = new GlisseMenuItemCollection();
    }

    public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(
        nameof(Items),
        typeof(GlisseMenuItemCollection),
        typeof(Menu),
        new PropertyMetadata(null));

    /// <summary>The actions, in order. A <see cref="GlisseMenuSeparator"/> rules off a group.</summary>
    public GlisseMenuItemCollection Items
    {
        get => (GlisseMenuItemCollection)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(object),
        typeof(Menu),
        new PropertyMetadata(null));

    /// <summary>
    /// The trigger's icon. Left null, an ellipsis, as in the web library.
    /// </summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public static readonly DependencyProperty AlignmentProperty = DependencyProperty.Register(
        nameof(Alignment),
        typeof(PopupAlignment),
        typeof(Menu),
        new PropertyMetadata(PopupAlignment.End));

    /// <summary>The trigger edge the menu lines up with.</summary>
    public PopupAlignment Alignment
    {
        get => (PopupAlignment)GetValue(AlignmentProperty);
        set => SetValue(AlignmentProperty, value);
    }

    /// <summary>Raised when the menu opens or closes.</summary>
    public event EventHandler<bool>? OpenChanged;

    public bool IsOpen => _popup?.IsOpen == true;

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // The web library's trigger falls back to an ellipsis, so an unset icon
        // still reads as "more actions" rather than an empty button.
        Icon ??= new FontIcon { Glyph = "", FontSize = 16 };

        if (_trigger is not null)
        {
            _trigger.Click -= OnTriggerClick;
        }

        _trigger = GetTemplateChild(TriggerPartName) as Microsoft.UI.Xaml.Controls.Primitives.ButtonBase;

        if (_trigger is not null)
        {
            _trigger.Click += OnTriggerClick;

            // The trigger and the menu share one name, as the web library's
            // required aria-label does.
            var name = AutomationProperties.GetName(this);

            if (!string.IsNullOrEmpty(name))
            {
                AutomationProperties.SetName(_trigger, name);
            }
        }
    }

    private void OnTriggerClick(object sender, RoutedEventArgs args)
    {
        if (IsOpen)
        {
            Close();
            return;
        }

        Open();
    }

    /// <summary>Opens the menu against its trigger.</summary>
    public void Open()
    {
        Show(null);
    }

    /// <summary>Opens the menu at a point inside this control.</summary>
    internal void Show(Point? at)
    {
        if (!IsEnabled || Items.Count == 0)
        {
            return;
        }

        if (_popup is null)
        {
            _rows = new MenuRowPanel();
            _rows.ItemInvoked += OnItemInvoked;

            _popup = new GlassPopupHost(this);
            _popup.Card = _rows;
            _popup.Opened += (_, _) => _rows.TakeFocus();
            _popup.Closed += (_, _) => OpenChanged?.Invoke(this, false);
        }

        _popup.Alignment = Alignment;
        _rows!.SetItems(Items);

        if (!string.IsNullOrEmpty(AutomationProperties.GetName(this)))
        {
            AutomationProperties.SetName(_rows, AutomationProperties.GetName(this));
        }

        _popup.Open(at);
        OpenChanged?.Invoke(this, true);
    }

    public void Close()
    {
        _popup?.Close();
    }

    private void OnItemInvoked(object? sender, GlisseMenuItem item)
    {
        Close();
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new MenuAutomationPeer(this);
    }

    private sealed partial class MenuAutomationPeer : FrameworkElementAutomationPeer
    {
        internal MenuAutomationPeer(Menu owner)
            : base(owner)
        {
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.MenuItem;
        }
    }
}

/// <summary>
/// A glass menu that opens where an area is right-clicked.
/// </summary>
public partial class ContextMenu : ContentControl
{
    private GlassPopupHost? _popup;
    private MenuRowPanel? _rows;

    public ContextMenu()
    {
        DefaultStyleKey = typeof(ContextMenu);
        Items = new GlisseMenuItemCollection();
    }

    public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(
        nameof(Items),
        typeof(GlisseMenuItemCollection),
        typeof(ContextMenu),
        new PropertyMetadata(null));

    public GlisseMenuItemCollection Items
    {
        get => (GlisseMenuItemCollection)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    public static readonly DependencyProperty IsMenuEnabledProperty = DependencyProperty.Register(
        nameof(IsMenuEnabled),
        typeof(bool),
        typeof(ContextMenu),
        new PropertyMetadata(true));

    /// <summary>
    /// Set false to leave the system's own menu in place, as the web library's
    /// <c>disabled</c> does for the browser's.
    /// </summary>
    public bool IsMenuEnabled
    {
        get => (bool)GetValue(IsMenuEnabledProperty);
        set => SetValue(IsMenuEnabledProperty, value);
    }

    /// <summary>Raised when the menu opens or closes.</summary>
    public event EventHandler<bool>? OpenChanged;

    protected override void OnRightTapped(RightTappedRoutedEventArgs e)
    {
        base.OnRightTapped(e);

        if (!IsMenuEnabled || Items.Count == 0)
        {
            return;
        }

        // Marking it handled is what stops the system menu from also opening.
        e.Handled = true;
        Show(e.GetPosition(this));
    }

    /// <summary>Opens the menu at a point inside this control.</summary>
    public void Show(Point at)
    {
        if (_popup is null)
        {
            _rows = new MenuRowPanel();
            _rows.ItemInvoked += (_, _) => _popup?.Close();

            _popup = new GlassPopupHost(this);
            _popup.Card = _rows;
            _popup.Opened += (_, _) => _rows.TakeFocus();
            _popup.Closed += (_, _) => OpenChanged?.Invoke(this, false);
        }

        _rows!.SetItems(Items);

        if (!string.IsNullOrEmpty(AutomationProperties.GetName(this)))
        {
            AutomationProperties.SetName(_rows, AutomationProperties.GetName(this));
        }

        _popup.Open(at);
        OpenChanged?.Invoke(this, true);
    }
}
