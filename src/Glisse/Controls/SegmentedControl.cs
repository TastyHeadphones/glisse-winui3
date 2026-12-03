using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Windows.System;

namespace Glisse.Controls;

/// <summary>
/// A choice between a few options, under a thumb that lifts into a lens.
/// </summary>
/// <remarks>
/// The segments are generated rather than templated. A sliding thumb has to
/// measure the item it is moving to, which means the control needs direct hold
/// of each one; going through an items panel and a container style would put a
/// generated wrapper between the two and make the geometry guesswork.
/// </remarks>
[ContentProperty(Name = nameof(Items))]
public partial class SegmentedControl : Control
{
    private const string SegmentsPartName = "PART_Segments";
    private const string ThumbPartName = "PART_Thumb";

    private Panel? _segments;
    private FrameworkElement? _thumb;
    private SlidingThumb? _slider;
    private double _naturalWidth;

    public SegmentedControl()
    {
        DefaultStyleKey = typeof(SegmentedControl);
        IsTabStop = true;
        Items = new GlisseItemCollection();
        Items.CollectionChanged += (_, _) => Rebuild();
        SizeChanged += (_, _) => SyncThumb(animate: false);
        Loaded += (_, _) =>
        {
            ApplyMetrics();
            Rebuild();
        };
    }

    public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(
        nameof(Items),
        typeof(GlisseItemCollection),
        typeof(SegmentedControl),
        new PropertyMetadata(null));

    /// <summary>The segments, in order.</summary>
    public GlisseItemCollection Items
    {
        get => (GlisseItemCollection)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(string),
        typeof(SegmentedControl),
        new PropertyMetadata(null, OnValueChanged));

    /// <summary>The chosen segment's <see cref="GlisseItem.Value"/>, or null.</summary>
    public string? Value
    {
        get => (string?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size),
        typeof(GlisseSize),
        typeof(SegmentedControl),
        new PropertyMetadata(GlisseSize.Inherit, OnSizeChanged));

    public GlisseSize Size
    {
        get => (GlisseSize)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>Raised after <see cref="Value"/> changes.</summary>
    public event EventHandler<string?>? ValueChanged;

    private static void OnValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var control = (SegmentedControl)sender;
        control.UpdateSelection(animate: true);
        control.ValueChanged?.Invoke(control, control.Value);
    }

    private static void OnSizeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((SegmentedControl)sender).ApplyMetrics();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _segments = GetTemplateChild(SegmentsPartName) as Panel;
        _thumb = GetTemplateChild(ThumbPartName) as FrameworkElement;

        _slider = _segments is not null && _thumb is not null
            ? new SlidingThumb(_thumb, _segments)
            : null;

        ApplyMetrics();
        Rebuild();
    }

    private void ApplyMetrics()
    {
        var metrics = SizeMetrics.Resolve(this, Size);
        Height = metrics.Height;
        MinHeight = metrics.Height;
        CornerRadius = metrics.CornerRadius;
        FontSize = metrics.FontSize;
    }

    private void Rebuild()
    {
        if (_segments is null)
        {
            return;
        }

        foreach (var child in _segments.Children.OfType<SegmentButton>())
        {
            child.Click -= OnSegmentClick;
            child.SizeChanged -= OnSegmentSizeChanged;
        }

        _segments.Children.Clear();
        _slider?.Invalidate();

        var metrics = SizeMetrics.Resolve(this, Size);

        foreach (var item in Items)
        {
            var segment = new SegmentButton
            {
                Item = item,
                Content = item.Label ?? item.Value,
                IsEnabled = item.IsEnabled,
                FontSize = metrics.FontSize,
                Padding = new Thickness(metrics.Padding.Left, 0, metrics.Padding.Right, 0),
            };

            segment.Click += OnSegmentClick;
            segment.SizeChanged += OnSegmentSizeChanged;
            _segments.Children.Add(segment);
        }

        EqualiseWidths(metrics);

        // The first segment is chosen when nothing is, which keeps the thumb on
        // screen; the web library allows a null value, so only default when the
        // caller never set one.
        if (Value is null && Items.Count > 0)
        {
            Value = Items[0].Value;
            return;
        }

        UpdateSelection(animate: false);
    }

    /// <summary>
    /// Gives every segment the width of the widest, as the web library does
    /// with one fixed tab width. Two things depend on it: the thumb is one
    /// shape slid from segment to segment rather than stretched to each, so its
    /// round ends stay round; and the chosen label can be drawn a weight
    /// heavier without nudging the labels beside it.
    /// </summary>
    private void EqualiseWidths(SizeMetrics metrics)
    {
        if (_segments is null)
        {
            return;
        }

        var segments = _segments.Children.OfType<SegmentButton>().ToList();
        var widest = 0d;

        foreach (var segment in segments)
        {
            segment.Width = double.NaN;
            segment.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            widest = Math.Max(widest, segment.DesiredSize.Width);
        }

        // Two pixels of slack for the heavier weight of whichever is chosen.
        _naturalWidth = Math.Max(Math.Ceiling(widest) + 2d, metrics.Height * 2d);

        foreach (var segment in segments)
        {
            segment.Width = _naturalWidth;
        }

        InvalidateMeasure();
    }

    /// <summary>
    /// A stretched control shares the width it is given equally between its
    /// segments, as a segmented control across the top of a sheet does. Left
    /// to its own size, every segment is as wide as the widest label.
    /// </summary>
    protected override Windows.Foundation.Size MeasureOverride(Windows.Foundation.Size availableSize)
    {
        if (_segments is not null && _naturalWidth > 0)
        {
            var segments = _segments.Children.OfType<SegmentButton>().ToList();
            var width = _naturalWidth;

            if (HorizontalAlignment == HorizontalAlignment.Stretch
                && segments.Count > 0
                && !double.IsInfinity(availableSize.Width))
            {
                // The track is inset two pixels either side of the segments.
                width = Math.Max(width, Math.Floor((availableSize.Width - 4d) / segments.Count));
            }

            foreach (var segment in segments)
            {
                if (Math.Abs(segment.Width - width) > 0.5)
                {
                    segment.Width = width;
                }
            }
        }

        return base.MeasureOverride(availableSize);
    }

    /// <summary>
    /// A segment has been arranged, or re-arranged at a new width. The thumb is
    /// placed from the chosen segment's arranged bounds, so this is the first
    /// moment it can be, and the control's own size need not have changed.
    /// </summary>
    private void OnSegmentSizeChanged(object sender, SizeChangedEventArgs args)
    {
        _slider?.Invalidate();
        SyncThumb(animate: false);
    }

    private void OnSegmentClick(object sender, RoutedEventArgs args)
    {
        if (sender is SegmentButton { Item: not null } segment)
        {
            Value = segment.Item.Value;
        }
    }

    private void UpdateSelection(bool animate)
    {
        if (_segments is null)
        {
            return;
        }

        foreach (var segment in _segments.Children.OfType<SegmentButton>())
        {
            segment.IsSelected = segment.Item?.Value == Value;
        }

        SyncThumb(animate);
    }

    private void SyncThumb(bool animate)
    {
        if (_segments is null || _slider is null)
        {
            return;
        }

        var selected = _segments.Children
            .OfType<SegmentButton>()
            .FirstOrDefault(segment => segment.IsSelected);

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
        return new SegmentedControlAutomationPeer(this);
    }

    private sealed partial class SegmentedControlAutomationPeer : FrameworkElementAutomationPeer
    {
        internal SegmentedControlAutomationPeer(SegmentedControl owner)
            : base(owner)
        {
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Tab;
        }
    }
}

/// <summary>One segment. Internal chrome; not part of the public API.</summary>
public partial class SegmentButton : Microsoft.UI.Xaml.Controls.Button
{
    public SegmentButton()
    {
        DefaultStyleKey = typeof(SegmentButton);
    }

    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected),
        typeof(bool),
        typeof(SegmentButton),
        new PropertyMetadata(false, OnIsSelectedChanged));

    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    internal GlisseItem? Item { get; set; }

    private static void OnIsSelectedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((SegmentButton)sender).UpdateStates();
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
        return new SegmentButtonAutomationPeer(this);
    }

    private sealed partial class SegmentButtonAutomationPeer : ButtonAutomationPeer, ISelectionItemProvider
    {
        private readonly SegmentButton _owner;

        internal SegmentButtonAutomationPeer(SegmentButton owner)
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
            return string.IsNullOrEmpty(name)
                ? _owner.Item?.DisplayText ?? string.Empty
                : name;
        }
    }
}
