using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Windows.System;

namespace Glisse.Controls;

/// <summary>
/// A glass field that lists what matches as you type.
/// </summary>
[ContentProperty(Name = nameof(Items))]
public partial class Combobox : Control
{
    private const string InputPartName = "PART_Input";

    private Input? _input;
    private GlassPopupHost? _popup;
    private ListRowPanel? _rows;
    private bool _suppressFilter;

    public Combobox()
    {
        DefaultStyleKey = typeof(Combobox);
        Items = new GlisseItemCollection();
        Items.CollectionChanged += (_, _) => RefreshRows();
        Loaded += (_, _) => ApplyMetrics();
    }

    public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(
        nameof(Items),
        typeof(GlisseItemCollection),
        typeof(Combobox),
        new PropertyMetadata(null));

    public GlisseItemCollection Items
    {
        get => (GlisseItemCollection)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(string),
        typeof(Combobox),
        new PropertyMetadata(null, OnValueChanged));

    /// <summary>
    /// The chosen item's value, or null when the field is emptied.
    /// </summary>
    public string? Value
    {
        get => (string?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public static readonly DependencyProperty InputTextProperty = DependencyProperty.Register(
        nameof(InputText),
        typeof(string),
        typeof(Combobox),
        new PropertyMetadata(string.Empty, OnInputTextChanged));

    /// <summary>What is typed in the field.</summary>
    public string InputText
    {
        get => (string)GetValue(InputTextProperty);
        set => SetValue(InputTextProperty, value ?? string.Empty);
    }

    public static readonly DependencyProperty PlaceholderTextProperty = DependencyProperty.Register(
        nameof(PlaceholderText),
        typeof(string),
        typeof(Combobox),
        new PropertyMetadata(string.Empty));

    public string PlaceholderText
    {
        get => (string)GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(object),
        typeof(Combobox),
        new PropertyMetadata(null, OnIconChanged));

    /// <summary>Shown before the text.</summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public static readonly DependencyProperty EmptyContentProperty = DependencyProperty.Register(
        nameof(EmptyContent),
        typeof(object),
        typeof(Combobox),
        new PropertyMetadata("No results"));

    /// <summary>What the list shows when nothing matches.</summary>
    public object? EmptyContent
    {
        get => GetValue(EmptyContentProperty);
        set => SetValue(EmptyContentProperty, value);
    }

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size),
        typeof(GlisseSize),
        typeof(Combobox),
        new PropertyMetadata(GlisseSize.Inherit, OnSizeChanged));

    public GlisseSize Size
    {
        get => (GlisseSize)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>
    /// Which items match what is typed. Null means the default: the label
    /// contains the text, in any case.
    /// </summary>
    public Func<GlisseItem, string, bool>? Filter { get; set; }

    /// <summary>Raised after <see cref="Value"/> changes.</summary>
    public event EventHandler<string?>? ValueChanged;

    /// <summary>Raised as the typed text changes, for fetching matching items.</summary>
    public event EventHandler<string>? InputTextChanged;

    private static void OnValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var combobox = (Combobox)sender;
        combobox.ValueChanged?.Invoke(combobox, combobox.Value);
    }

    private static void OnInputTextChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var combobox = (Combobox)sender;

        if (combobox._input is not null)
        {
            combobox._input.Text = combobox.InputText;
        }

        combobox.InputTextChanged?.Invoke(combobox, combobox.InputText);

        // Emptying the field clears the choice, as in the web library.
        if (string.IsNullOrEmpty(combobox.InputText))
        {
            combobox.Value = null;
        }

        if (!combobox._suppressFilter)
        {
            combobox.RefreshRows();
        }
    }

    private static void OnIconChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var combobox = (Combobox)sender;

        if (combobox._input is not null)
        {
            combobox._input.Icon = combobox.Icon;
        }
    }

    private static void OnSizeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((Combobox)sender).ApplyMetrics();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_input is not null)
        {
            _input.TextChanged -= OnInputTyped;
        }

        _input = GetTemplateChild(InputPartName) as Input;

        if (_input is not null)
        {
            _input.Text = InputText;
            _input.Icon = Icon;
            _input.PlaceholderText = PlaceholderText;
            _input.IsClearable = true;
            _input.TextChanged += OnInputTyped;
        }

        ApplyMetrics();
    }

    private void ApplyMetrics()
    {
        var metrics = SizeMetrics.Resolve(this, Size);
        Height = metrics.Height;
        MinHeight = metrics.Height;

        if (_input is not null)
        {
            _input.Size = Size == GlisseSize.Inherit ? SizeMetrics.InheritedSize(this) : Size;
        }
    }

    private void OnInputTyped(object? sender, string text)
    {
        InputText = text;

        if (!IsOpen && !string.IsNullOrEmpty(text))
        {
            Open();
        }
    }

    private bool IsOpen => _popup?.IsOpen == true;

    /// <summary>The items that match what is typed.</summary>
    private IReadOnlyList<GlisseItem> Matches()
    {
        if (string.IsNullOrWhiteSpace(InputText))
        {
            return Items.ToList();
        }

        var predicate = Filter ?? DefaultFilter;
        return Items.Where(item => predicate(item, InputText)).ToList();
    }

    private static bool DefaultFilter(GlisseItem item, string text)
    {
        return item.DisplayText.Contains(text, StringComparison.CurrentCultureIgnoreCase);
    }

    /// <summary>Opens the list of matches.</summary>
    public void Open()
    {
        if (!IsEnabled)
        {
            return;
        }

        if (_popup is null)
        {
            _rows = new ListRowPanel
            {
                MinWidth = ActualWidth,
                EmptyContent = EmptyContent,

                // The first match is lit, because Enter takes it.
                HighlightsFirst = true,
            };

            _rows.ItemInvoked += OnRowInvoked;

            // The keyboard stays in the field while the list is open, so the
            // card must not be a popup that takes focus.
            _popup = new GlassPopupHost(this, keepsFocusOnAnchor: true)
            {
                Card = _rows,
                Alignment = PopupAlignment.Start,
            };
        }

        _rows!.MinWidth = ActualWidth;
        _rows.EmptyContent = EmptyContent;
        _rows.SetItems(Matches(), Value);
        _popup.Open();
    }

    private void RefreshRows()
    {
        if (!IsOpen)
        {
            return;
        }

        _rows?.SetItems(Matches(), Value);

        // The card has grown or shrunk with what matches.
        _popup?.Reflow();
    }

    private void OnRowInvoked(object? sender, GlisseItem item)
    {
        // Setting the text must not re-filter and reopen the list: the choice
        // is already made.
        _suppressFilter = true;
        InputText = item.DisplayText;
        _suppressFilter = false;

        Value = item.Value;
        _popup?.Close();
        _input?.CaretToEnd();
    }

    /// <remarks>
    /// Taken on the way down to the text box, which would otherwise spend the
    /// arrows on moving its caret.
    /// </remarks>
    protected override void OnPreviewKeyDown(KeyRoutedEventArgs e)
    {
        base.OnPreviewKeyDown(e);

        if (e.Handled)
        {
            return;
        }

        switch (e.Key)
        {
            case VirtualKey.Down when !IsOpen:
                Open();
                e.Handled = true;
                break;
            case VirtualKey.Down or VirtualKey.Up when IsOpen:
                e.Handled = _rows?.MoveHighlight(e.Key) == true;
                break;
            case VirtualKey.Escape when IsOpen:
                _popup?.Close();
                e.Handled = true;
                break;
            case VirtualKey.Enter when IsOpen:
                var chosen = _rows?.HighlightedItem ?? Matches().FirstOrDefault(item => item.IsEnabled);
                if (chosen is not null)
                {
                    OnRowInvoked(this, chosen);
                    e.Handled = true;
                }

                break;
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ComboboxAutomationPeer(this);
    }

    private sealed partial class ComboboxAutomationPeer : FrameworkElementAutomationPeer
    {
        internal ComboboxAutomationPeer(Combobox owner)
            : base(owner)
        {
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.ComboBox;
        }
    }
}
