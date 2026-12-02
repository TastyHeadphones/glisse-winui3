using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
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
            _segments.Children.Add(segment);
        }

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
public partial class SegmentButton : Microsoft.UI.Xaml.Controls.Primitives.ButtonBase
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

    private sealed partial class SegmentButtonAutomationPeer : FrameworkElementAutomationPeer
    {
        private readonly SegmentButton _owner;

        internal SegmentButtonAutomationPeer(SegmentButton owner)
            : base(owner)
        {
            _owner = owner;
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
