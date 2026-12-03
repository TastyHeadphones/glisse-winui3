using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Windows.System;

namespace Glisse.Controls;

/// <summary>
/// A glass button that shows one choice and pops the rest up in a glass list.
/// </summary>
/// <remarks>
/// The web library hands this to the browser's own <c>select</c>, which brings
/// the platform's list with it. WinUI has no equivalent that would come out as
/// glass, so the list is a Glisse popup - which also means the open animation
/// matches Menu's.
/// </remarks>
[ContentProperty(Name = nameof(Items))]
public partial class Select : Control
{
    private const string TriggerPartName = "PART_Trigger";
    private const string DisplayPartName = "PART_Display";

    private Microsoft.UI.Xaml.Controls.Primitives.ButtonBase? _trigger;
    private GlassPopupHost? _popup;
    private ListRowPanel? _rows;

    public Select()
    {
        DefaultStyleKey = typeof(Select);
        Items = new GlisseItemCollection();
        Items.CollectionChanged += (_, _) => OnItemsChanged();
        Loaded += (_, _) => ApplyMetrics();
    }

    public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(
        nameof(Items),
        typeof(GlisseItemCollection),
        typeof(Select),
        new PropertyMetadata(null));

    public GlisseItemCollection Items
    {
        get => (GlisseItemCollection)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(string),
        typeof(Select),
        new PropertyMetadata(null, OnValueChanged));

    /// <summary>
    /// The chosen item's value. Defaults to the first item, as the web
    /// library's own select does.
    /// </summary>
    public string? Value
    {
        get => (string?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size),
        typeof(GlisseSize),
        typeof(Select),
        new PropertyMetadata(GlisseSize.Inherit, OnSizeChanged));

    public GlisseSize Size
    {
        get => (GlisseSize)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>Raised after <see cref="Value"/> changes.</summary>
    public event EventHandler<string?>? ValueChanged;

    /// <summary>The chosen item, or null.</summary>
    public GlisseItem? SelectedItem => Items.FirstOrDefault(item => item.Value == Value);

    private static void OnValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var select = (Select)sender;
        select.UpdateDisplay();
        select.ValueChanged?.Invoke(select, select.Value);
    }

    private static void OnSizeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((Select)sender).ApplyMetrics();
    }

    private void OnItemsChanged()
    {
        if (Value is null && Items.Count > 0)
        {
            Value = Items[0].Value;
        }

        _rows?.SetItems(Items, Value);
        UpdateDisplay();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_trigger is not null)
        {
            _trigger.Click -= OnTriggerClick;
        }

        _trigger = GetTemplateChild(TriggerPartName) as Microsoft.UI.Xaml.Controls.Primitives.ButtonBase;

        if (_trigger is not null)
        {
            _trigger.Click += OnTriggerClick;
        }

        ApplyMetrics();
        OnItemsChanged();
    }

    private void ApplyMetrics()
    {
        var metrics = SizeMetrics.Resolve(this, Size);
        Height = metrics.Height;
        MinHeight = metrics.Height;
        CornerRadius = metrics.CornerRadius;
        FontSize = metrics.FontSize;
        Padding = new Thickness(metrics.Padding.Left, 0, metrics.Padding.Right - 4, 0);
    }

    private void UpdateDisplay()
    {
        if (GetTemplateChild(DisplayPartName) is ContentPresenter display)
        {
            display.Content = SelectedItem?.Label ?? SelectedItem?.Value ?? string.Empty;
        }
    }

    private void OnTriggerClick(object sender, RoutedEventArgs args)
    {
        Open();
    }

    /// <summary>Opens the list.</summary>
    public void Open()
    {
        if (!IsEnabled || Items.Count == 0)
        {
            return;
        }

        if (_popup is null)
        {
            _rows = new ListRowPanel { MinWidth = ActualWidth };
            _rows.ItemInvoked += OnRowInvoked;

            _popup = new GlassPopupHost(this)
            {
                Card = _rows,
                Alignment = PopupAlignment.Start,
            };

            // The list opens with the keyboard on the current choice, and the
            // arrows move from there.
            _popup.Opened += (_, _) => _rows.TakeFocus();
        }

        _rows!.MinWidth = ActualWidth;
        _rows.SetItems(Items, Value);
        _popup.Open();
    }

    private void OnRowInvoked(object? sender, GlisseItem item)
    {
        Value = item.Value;
        _popup?.Close();
        Focus(FocusState.Programmatic);
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (!IsEnabled || Items.Count == 0)
        {
            return;
        }

        var selectable = Items.Where(item => item.IsEnabled).ToList();
        var index = selectable.FindIndex(item => item.Value == Value);

        switch (e.Key)
        {
            case VirtualKey.Space or VirtualKey.Enter:
                Open();
                e.Handled = true;
                break;

            // Arrows step through the options without opening the list, which
            // is how a native select behaves.
            case VirtualKey.Up or VirtualKey.Left when index > 0:
                Value = selectable[index - 1].Value;
                e.Handled = true;
                break;
            case VirtualKey.Down or VirtualKey.Right when index >= 0 && index < selectable.Count - 1:
                Value = selectable[index + 1].Value;
                e.Handled = true;
                break;
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SelectAutomationPeer(this);
    }

    private sealed partial class SelectAutomationPeer : FrameworkElementAutomationPeer, IValueProvider
    {
        private readonly Select _owner;

        internal SelectAutomationPeer(Select owner)
            : base(owner)
        {
            _owner = owner;
        }

        public bool IsReadOnly => !_owner.IsEnabled;

        public string Value => _owner.SelectedItem?.DisplayText ?? string.Empty;

        public void SetValue(string value)
        {
            var match = _owner.Items.FirstOrDefault(item => item.DisplayText == value);

            if (match is not null)
            {
                _owner.Value = match.Value;
            }
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.ComboBox;
        }

        protected override object GetPatternCore(PatternInterface patternInterface)
        {
            return patternInterface == PatternInterface.Value ? this : base.GetPatternCore(patternInterface);
        }
    }
}
