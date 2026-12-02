using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Controls;

/// <summary>
/// The glass card of rows that <see cref="Select"/> and <see cref="Combobox"/>
/// pop up. Internal chrome; not part of the public API.
/// </summary>
/// <remarks>
/// Both controls show the same thing - a scrollable list of items with one
/// marked as chosen - so the card is one control they each fill.
/// </remarks>
public partial class ListRowPanel : Control
{
    private const string RowsPartName = "PART_Rows";
    private const string EmptyPartName = "PART_Empty";

    private Panel? _rows;

    public ListRowPanel()
    {
        DefaultStyleKey = typeof(ListRowPanel);
    }

    public static readonly DependencyProperty EmptyContentProperty = DependencyProperty.Register(
        nameof(EmptyContent),
        typeof(object),
        typeof(ListRowPanel),
        new PropertyMetadata("No results"));

    /// <summary>What shows when there is nothing to list.</summary>
    public object? EmptyContent
    {
        get => GetValue(EmptyContentProperty);
        set => SetValue(EmptyContentProperty, value);
    }

    /// <summary>Raised when a row is chosen.</summary>
    public event EventHandler<GlisseItem>? ItemInvoked;

    private IReadOnlyList<GlisseItem> _pending = Array.Empty<GlisseItem>();
    private string? _pendingSelection;

    /// <summary>Fills the card. Safe to call before the template is applied.</summary>
    internal void SetItems(IEnumerable<GlisseItem> items, string? selectedValue)
    {
        _pending = items.ToList();
        _pendingSelection = selectedValue;
        Fill();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _rows = GetTemplateChild(RowsPartName) as Panel;
        Fill();
    }

    private void Fill()
    {
        if (_rows is null)
        {
            return;
        }

        foreach (var existing in _rows.Children.OfType<ListRow>())
        {
            existing.Click -= OnRowClick;
        }

        _rows.Children.Clear();

        foreach (var item in _pending)
        {
            var row = new ListRow
            {
                Item = item,
                Content = item.Label ?? item.Value,
                Icon = item.Icon,
                IsEnabled = item.IsEnabled,
                IsSelected = item.Value == _pendingSelection,
            };

            row.Click += OnRowClick;
            _rows.Children.Add(row);
        }

        VisualStateManager.GoToState(this, _pending.Count == 0 ? "Empty" : "HasItems", false);
    }

    private void OnRowClick(object sender, RoutedEventArgs args)
    {
        if (sender is ListRow { Item: not null } row)
        {
            ItemInvoked?.Invoke(this, row.Item);
        }
    }
}

/// <summary>One row in a popped-up list. Internal chrome.</summary>
public partial class ListRow : Microsoft.UI.Xaml.Controls.Primitives.ButtonBase
{
    public ListRow()
    {
        DefaultStyleKey = typeof(ListRow);
    }

    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected),
        typeof(bool),
        typeof(ListRow),
        new PropertyMetadata(false, OnVisualChanged));

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(object),
        typeof(ListRow),
        new PropertyMetadata(null, OnVisualChanged));

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    internal GlisseItem? Item { get; set; }

    private static void OnVisualChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((ListRow)sender).UpdateStates();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateStates();
    }

    private void UpdateStates()
    {
        VisualStateManager.GoToState(this, IsSelected ? "Selected" : "Unselected", true);
        VisualStateManager.GoToState(this, Icon is null ? "NoIcon" : "WithIcon", true);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ListRowAutomationPeer(this);
    }

    private sealed partial class ListRowAutomationPeer : FrameworkElementAutomationPeer
    {
        private readonly ListRow _owner;

        internal ListRowAutomationPeer(ListRow owner)
            : base(owner)
        {
            _owner = owner;
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.ListItem;
        }

        protected override string GetNameCore()
        {
            var name = base.GetNameCore();
            return string.IsNullOrEmpty(name) ? _owner.Item?.DisplayText ?? string.Empty : name;
        }
    }
}
