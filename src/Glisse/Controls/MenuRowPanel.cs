using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace Glisse.Controls;

/// <summary>
/// The glass card of actions that <see cref="Menu"/> and
/// <see cref="ContextMenu"/> open. Internal chrome; not part of the public API.
/// </summary>
public partial class MenuRowPanel : Control
{
    private const string RowsPartName = "PART_Rows";

    private Panel? _rows;
    private IReadOnlyList<GlisseMenuItem> _pending = Array.Empty<GlisseMenuItem>();

    public MenuRowPanel()
    {
        DefaultStyleKey = typeof(MenuRowPanel);
    }

    /// <summary>Raised when an action is chosen.</summary>
    public event EventHandler<GlisseMenuItem>? ItemInvoked;

    internal void SetItems(IEnumerable<GlisseMenuItem> items)
    {
        _pending = items.ToList();
        Fill();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _rows = GetTemplateChild(RowsPartName) as Panel;
        Fill();
    }

    /// <summary>
    /// Hands the keyboard to the card. No row is lit until an arrow is
    /// pressed, as in a menu opened with the pointer on macOS.
    /// </summary>
    internal void TakeFocus()
    {
        Focus(FocusState.Programmatic);
    }

    /// <remarks>
    /// Taken on the way down, before the scroller inside the card sees the
    /// arrows and spends them on scrolling.
    /// </remarks>
    protected override void OnPreviewKeyDown(KeyRoutedEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        if (!e.Handled && RowNavigation.MoveFocus(_rows, e.Key))
        {
            e.Handled = true;
        }
    }

    private void Fill()
    {
        if (_rows is null)
        {
            return;
        }

        foreach (var existing in _rows.Children.OfType<MenuRow>())
        {
            existing.Click -= OnRowClick;
        }

        _rows.Children.Clear();

        foreach (var item in _pending)
        {
            // A separator is an item in the same list, as in the web library,
            // where it is the string "separator".
            if (item is GlisseMenuSeparator)
            {
                _rows.Children.Add(new Border
                {
                    Height = 1,
                    Margin = new Thickness(8, 4, 8, 4),
                    Background = ThemeTokens.Brush(this, "GlisseSeparatorBrush"),
                });

                continue;
            }

            var row = new MenuRow
            {
                Item = item,
                Content = item.Label,
                Icon = item.Icon,
                IsEnabled = item.IsEnabled,
                IsDestructive = item.IsDestructive,
            };

            row.Click += OnRowClick;
            _rows.Children.Add(row);
        }
    }

    private void OnRowClick(object sender, RoutedEventArgs args)
    {
        if (sender is MenuRow { Item: not null } row)
        {
            row.Item.RaiseSelected();
            ItemInvoked?.Invoke(this, row.Item);
        }
    }
}

/// <summary>One action in a menu. Internal chrome.</summary>
public partial class MenuRow : Microsoft.UI.Xaml.Controls.Button
{
    public MenuRow()
    {
        DefaultStyleKey = typeof(MenuRow);
    }

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(object),
        typeof(MenuRow),
        new PropertyMetadata(null, OnVisualChanged));

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public static readonly DependencyProperty IsDestructiveProperty = DependencyProperty.Register(
        nameof(IsDestructive),
        typeof(bool),
        typeof(MenuRow),
        new PropertyMetadata(false, OnVisualChanged));

    public bool IsDestructive
    {
        get => (bool)GetValue(IsDestructiveProperty);
        set => SetValue(IsDestructiveProperty, value);
    }

    internal GlisseMenuItem? Item { get; set; }

    private static void OnVisualChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((MenuRow)sender).UpdateStates();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateStates();
    }

    private void UpdateStates()
    {
        VisualStateManager.GoToState(this, IsDestructive ? "Destructive" : "NotDestructive", true);
        VisualStateManager.GoToState(this, Icon is null ? "NoIcon" : "WithIcon", true);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new MenuRowAutomationPeer(this);
    }

    private sealed partial class MenuRowAutomationPeer : ButtonAutomationPeer
    {
        private readonly MenuRow _owner;

        internal MenuRowAutomationPeer(MenuRow owner)
            : base(owner)
        {
            _owner = owner;
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.MenuItem;
        }

        protected override string GetNameCore()
        {
            var name = base.GetNameCore();
            return string.IsNullOrEmpty(name) ? _owner.Item?.DisplayText ?? string.Empty : name;
        }
    }
}
