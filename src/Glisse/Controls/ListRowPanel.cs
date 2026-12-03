using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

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

    /// <summary>
    /// Lights the first row whenever the card is filled. A combobox sets it:
    /// the keyboard stays in its field, and Enter takes the row that is lit.
    /// </summary>
    internal bool HighlightsFirst { get; set; }

    /// <summary>The row the keyboard is on, when there is one.</summary>
    internal GlisseItem? HighlightedItem =>
        RowNavigation.Rows(_rows).OfType<ListRow>().FirstOrDefault(row => row.IsHighlighted)?.Item;

    /// <summary>
    /// Moves the lit row without moving keyboard focus, for a card whose
    /// keyboard belongs to something else. True when the key was taken.
    /// </summary>
    internal bool MoveHighlight(VirtualKey key)
    {
        var rows = RowNavigation.Rows(_rows).OfType<ListRow>().ToList();
        var next = RowNavigation.Step(rows.FindIndex(row => row.IsHighlighted), rows.Count, key);

        if (next < 0)
        {
            return false;
        }

        for (var index = 0; index < rows.Count; index++)
        {
            rows[index].IsHighlighted = index == next;
        }

        rows[next].StartBringIntoView();
        return true;
    }

    /// <summary>
    /// Hands the keyboard to the card: to the chosen row when there is one, so
    /// the list opens on the current choice, and otherwise to the card itself,
    /// from where the first arrow lands on the first row.
    /// </summary>
    internal void TakeFocus()
    {
        var chosen = RowNavigation.Rows(_rows).OfType<ListRow>().FirstOrDefault(row => row.IsSelected);

        if (chosen is not null)
        {
            chosen.Focus(FocusState.Keyboard);
            chosen.StartBringIntoView();
            return;
        }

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

        if (HighlightsFirst
            && RowNavigation.Rows(_rows).OfType<ListRow>().FirstOrDefault() is { } first)
        {
            first.IsHighlighted = true;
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
public partial class ListRow : Microsoft.UI.Xaml.Controls.Button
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

    public static readonly DependencyProperty IsHighlightedProperty = DependencyProperty.Register(
        nameof(IsHighlighted),
        typeof(bool),
        typeof(ListRow),
        new PropertyMetadata(false, OnVisualChanged));

    /// <summary>
    /// The row the keyboard is on. It follows keyboard focus, and a card whose
    /// keyboard stays elsewhere sets it directly.
    /// </summary>
    public bool IsHighlighted
    {
        get => (bool)GetValue(IsHighlightedProperty);
        set => SetValue(IsHighlightedProperty, value);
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

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);

        // A press also focuses the row, and a press already shows as one.
        IsHighlighted = FocusState is FocusState.Keyboard or FocusState.Programmatic;
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        IsHighlighted = false;
    }

    private void UpdateStates()
    {
        VisualStateManager.GoToState(this, IsSelected ? "Selected" : "Unselected", true);
        VisualStateManager.GoToState(this, Icon is null ? "NoIcon" : "WithIcon", true);
        VisualStateManager.GoToState(this, IsHighlighted ? "Highlighted" : "NotHighlighted", true);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ListRowAutomationPeer(this);
    }

    private sealed partial class ListRowAutomationPeer : ButtonAutomationPeer, ISelectionItemProvider
    {
        private readonly ListRow _owner;

        internal ListRowAutomationPeer(ListRow owner)
            : base(owner)
        {
            _owner = owner;
        }

        public bool IsSelected => _owner.IsSelected;

        public IRawElementProviderSimple? SelectionContainer => null;

        public void AddToSelection() => Select();

        public void RemoveFromSelection()
        {
            // One is always chosen; choosing another is what clears this one.
        }

        // Choosing a row is pressing it, so the two patterns share one path.
        public void Select() => Invoke();

        protected override object GetPatternCore(PatternInterface patternInterface)
        {
            return patternInterface == PatternInterface.SelectionItem
                ? this
                : base.GetPatternCore(patternInterface);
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
