using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Windows.System;

namespace Glisse.Controls;

/// <summary>
/// A row of tabs on glass whose selection lifts into a lens while held.
/// </summary>
/// <remarks>
/// A tab may carry an icon above its label. Where the web library lets an item
/// become a link through <c>href</c> and a <c>link</c> component, a WinUI app
/// has no router to hand off to, so <see cref="ValueChanged"/> is the single
/// place navigation is driven from.
/// </remarks>
[ContentProperty(Name = nameof(Items))]
public partial class TabBar : Control
{
    private const string TabsPartName = "PART_Tabs";
    private const string ThumbPartName = "PART_Thumb";

    private Panel? _tabs;
    private FrameworkElement? _thumb;
    private SlidingThumb? _slider;

    public TabBar()
    {
        DefaultStyleKey = typeof(TabBar);
        IsTabStop = true;
        Items = new GlisseItemCollection();
        Items.CollectionChanged += (_, _) => Rebuild();
        SizeChanged += (_, _) => SyncThumb(animate: false);
    }

    public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(
        nameof(Items),
        typeof(GlisseItemCollection),
        typeof(TabBar),
        new PropertyMetadata(null));

    public GlisseItemCollection Items
    {
        get => (GlisseItemCollection)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(string),
        typeof(TabBar),
        new PropertyMetadata(null, OnValueChanged));

    public string? Value
    {
        get => (string?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>Raised after <see cref="Value"/> changes.</summary>
    public event EventHandler<string?>? ValueChanged;

    private static void OnValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var bar = (TabBar)sender;
        bar.UpdateSelection(animate: true);
        bar.ValueChanged?.Invoke(bar, bar.Value);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _tabs = GetTemplateChild(TabsPartName) as Panel;
        _thumb = GetTemplateChild(ThumbPartName) as FrameworkElement;

        _slider = _tabs is not null && _thumb is not null
            ? new SlidingThumb(_thumb, _tabs)
            : null;

        Rebuild();
    }

    private void Rebuild()
    {
        if (_tabs is null)
        {
            return;
        }

        foreach (var tab in _tabs.Children.OfType<TabButton>())
        {
            tab.Click -= OnTabClick;
            tab.SizeChanged -= OnTabSizeChanged;
        }

        _tabs.Children.Clear();
        _slider?.Invalidate();

        foreach (var item in Items)
        {
            var tab = new TabButton
            {
                Item = item,
                Content = item.Label ?? item.Value,
                Icon = item.Icon,
                IsEnabled = item.IsEnabled,
            };

            tab.Click += OnTabClick;
            tab.SizeChanged += OnTabSizeChanged;
            _tabs.Children.Add(tab);
        }

        UpdateSelection(animate: false);
    }

    /// <summary>
    /// The thumb is placed from the chosen tab's arranged bounds, and a tab
    /// can be arranged without the bar itself changing size.
    /// </summary>
    private void OnTabSizeChanged(object sender, SizeChangedEventArgs args)
    {
        _slider?.Invalidate();
        SyncThumb(animate: false);
    }

    private void OnTabClick(object sender, RoutedEventArgs args)
    {
        if (sender is TabButton { Item: not null } tab)
        {
            Value = tab.Item.Value;
        }
    }

    private void UpdateSelection(bool animate)
    {
        if (_tabs is null)
        {
            return;
        }

        foreach (var tab in _tabs.Children.OfType<TabButton>())
        {
            tab.IsSelected = tab.Item?.Value == Value;
        }

        SyncThumb(animate);
    }

    private void SyncThumb(bool animate)
    {
        if (_tabs is null || _slider is null)
        {
            return;
        }

        var selected = _tabs.Children.OfType<TabButton>().FirstOrDefault(tab => tab.IsSelected);
        _slider.MoveTo(selected, animate);
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (!IsEnabled || Items.Count == 0)
        {
            return;
        }

        var index = Items.ToList().FindIndex(item => item.Value == Value);

        var next = e.Key switch
        {
            VirtualKey.Left or VirtualKey.Up => index - 1,
            VirtualKey.Right or VirtualKey.Down => index + 1,
            VirtualKey.Home => 0,
            VirtualKey.End => Items.Count - 1,
            _ => index,
        };

        if (next == index || next < 0 || next >= Items.Count)
        {
            return;
        }

        Value = Items[next].Value;
        e.Handled = true;
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new TabBarAutomationPeer(this);
    }

    private sealed partial class TabBarAutomationPeer : FrameworkElementAutomationPeer
    {
        internal TabBarAutomationPeer(TabBar owner)
            : base(owner)
        {
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Tab;
        }
    }
}

/// <summary>One tab: an optional icon above a label. Internal chrome.</summary>
public partial class TabButton : Microsoft.UI.Xaml.Controls.Button
{
    public TabButton()
    {
        DefaultStyleKey = typeof(TabButton);
    }

    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected),
        typeof(bool),
        typeof(TabButton),
        new PropertyMetadata(false, OnIsSelectedChanged));

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(object),
        typeof(TabButton),
        new PropertyMetadata(null, OnIconChanged));

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    internal GlisseItem? Item { get; set; }

    private static void OnIsSelectedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((TabButton)sender).UpdateStates();
    }

    private static void OnIconChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((TabButton)sender).UpdateStates();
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
        return new TabButtonAutomationPeer(this);
    }

    private sealed partial class TabButtonAutomationPeer : ButtonAutomationPeer, ISelectionItemProvider
    {
        private readonly TabButton _owner;

        internal TabButtonAutomationPeer(TabButton owner)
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
            return AutomationControlType.TabItem;
        }

        protected override string GetNameCore()
        {
            var name = base.GetNameCore();
            return string.IsNullOrEmpty(name) ? _owner.Item?.DisplayText ?? string.Empty : name;
        }
    }
}
