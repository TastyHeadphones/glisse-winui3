using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Windows.System;

namespace Glisse.Controls;

/// <summary>
/// One of a few, as macOS radio buttons.
/// </summary>
[ContentProperty(Name = nameof(Items))]
public partial class RadioGroup : Control
{
    private const string ItemsPartName = "PART_Items";

    private Panel? _panel;

    public RadioGroup()
    {
        DefaultStyleKey = typeof(RadioGroup);
        Items = new GlisseItemCollection();
        Items.CollectionChanged += (_, _) => Rebuild();
        IsEnabledChanged += (_, _) => Rebuild();
    }

    public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(
        nameof(Items),
        typeof(GlisseItemCollection),
        typeof(RadioGroup),
        new PropertyMetadata(null));

    public GlisseItemCollection Items
    {
        get => (GlisseItemCollection)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(string),
        typeof(RadioGroup),
        new PropertyMetadata(null, OnValueChanged));

    /// <summary>The chosen item's value. Null by default - nothing is chosen.</summary>
    public string? Value
    {
        get => (string?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public static readonly DependencyProperty OrientationProperty = DependencyProperty.Register(
        nameof(Orientation),
        typeof(Orientation),
        typeof(RadioGroup),
        new PropertyMetadata(Orientation.Vertical, OnOrientationChanged));

    public Orientation Orientation
    {
        get => (Orientation)GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    /// <summary>Raised after <see cref="Value"/> changes.</summary>
    public event EventHandler<string?>? ValueChanged;

    private static void OnValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var group = (RadioGroup)sender;
        group.UpdateSelection();
        group.ValueChanged?.Invoke(group, group.Value);
    }

    private static void OnOrientationChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var group = (RadioGroup)sender;

        if (group._panel is StackPanel stack)
        {
            stack.Orientation = group.Orientation;
            stack.Spacing = group.Orientation == Orientation.Vertical ? 8 : 16;
        }
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _panel = GetTemplateChild(ItemsPartName) as Panel;

        if (_panel is StackPanel stack)
        {
            stack.Orientation = Orientation;
            stack.Spacing = Orientation == Orientation.Vertical ? 8 : 16;
        }

        Rebuild();
    }

    private void Rebuild()
    {
        if (_panel is null)
        {
            return;
        }

        foreach (var option in _panel.Children.OfType<RadioOption>())
        {
            option.Click -= OnOptionClick;
        }

        _panel.Children.Clear();

        foreach (var item in Items)
        {
            var option = new RadioOption
            {
                Item = item,
                Content = item.Label ?? item.Value,
                // The group being off turns every item off, as the web
                // library's `disabled` on the group does.
                IsEnabled = IsEnabled && item.IsEnabled,
                IsSelected = item.Value == Value,
            };

            option.Click += OnOptionClick;
            _panel.Children.Add(option);
        }
    }

    private void OnOptionClick(object sender, RoutedEventArgs args)
    {
        if (sender is RadioOption { Item: not null } option)
        {
            Value = option.Item.Value;
        }
    }

    private void UpdateSelection()
    {
        if (_panel is null)
        {
            return;
        }

        foreach (var option in _panel.Children.OfType<RadioOption>())
        {
            option.IsSelected = option.Item?.Value == Value;
        }
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (!IsEnabled || Items.Count == 0)
        {
            return;
        }

        // Arrow keys move through a radio group and choose as they go, which is
        // the platform convention for a single-choice set.
        var selectable = Items.Where(item => item.IsEnabled).ToList();

        if (selectable.Count == 0)
        {
            return;
        }

        var index = selectable.FindIndex(item => item.Value == Value);

        var next = e.Key switch
        {
            VirtualKey.Up or VirtualKey.Left => index <= 0 ? selectable.Count - 1 : index - 1,
            VirtualKey.Down or VirtualKey.Right => index < 0 || index == selectable.Count - 1 ? 0 : index + 1,
            _ => index,
        };

        if (next == index)
        {
            return;
        }

        Value = selectable[next].Value;
        e.Handled = true;
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new RadioGroupAutomationPeer(this);
    }

    private sealed partial class RadioGroupAutomationPeer : FrameworkElementAutomationPeer
    {
        internal RadioGroupAutomationPeer(RadioGroup owner)
            : base(owner)
        {
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Group;
        }
    }
}

/// <summary>One radio button and its label. Internal chrome.</summary>
public partial class RadioOption : Microsoft.UI.Xaml.Controls.Primitives.ButtonBase
{
    public RadioOption()
    {
        DefaultStyleKey = typeof(RadioOption);
    }

    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected),
        typeof(bool),
        typeof(RadioOption),
        new PropertyMetadata(false, OnIsSelectedChanged));

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    internal GlisseItem? Item { get; set; }

    private static void OnIsSelectedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((RadioOption)sender).UpdateStates();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateStates();
    }

    private void UpdateStates()
    {
        VisualStateManager.GoToState(this, IsSelected ? "Selected" : "Unselected", true);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new RadioOptionAutomationPeer(this);
    }

    private sealed partial class RadioOptionAutomationPeer : FrameworkElementAutomationPeer, ISelectionItemProvider
    {
        private readonly RadioOption _owner;

        internal RadioOptionAutomationPeer(RadioOption owner)
            : base(owner)
        {
            _owner = owner;
        }

        public bool IsSelected => _owner.IsSelected;

        public IRawElementProviderSimple? SelectionContainer => null;

        public void AddToSelection()
        {
            Select();
        }

        public void RemoveFromSelection()
        {
            // A radio button cannot be unchosen on its own; choosing another is
            // what clears it.
        }

        public void Select()
        {
            if (_owner.IsEnabled)
            {
                _owner.IsSelected = true;
            }
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.RadioButton;
        }

        protected override string GetNameCore()
        {
            var name = base.GetNameCore();
            return string.IsNullOrEmpty(name) ? _owner.Item?.DisplayText ?? string.Empty : name;
        }

        protected override object GetPatternCore(PatternInterface patternInterface)
        {
            return patternInterface == PatternInterface.SelectionItem
                ? this
                : base.GetPatternCore(patternInterface);
        }
    }
}
