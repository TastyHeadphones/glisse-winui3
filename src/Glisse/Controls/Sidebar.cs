using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace Glisse.Controls;

/// <summary>Which edge of the window the sidebar lives on.</summary>
public enum SidebarSide
{
    /// <summary>The leading edge: left in a left-to-right layout. The default.</summary>
    Start,

    /// <summary>The trailing edge.</summary>
    End,
}

/// <summary>What a sidebar does when it is closed.</summary>
public enum SidebarCollapsible
{
    /// <summary>Slides off the edge entirely and gives its width back. The default.</summary>
    Offcanvas,

    /// <summary>Shrinks to a rail of icons, with the labels taken away.</summary>
    Icon,

    /// <summary>Never closes.</summary>
    None,
}

/// <summary>How a menu row is sized.</summary>
public enum SidebarRowSize
{
    Small,
    Default,
    Large,
}

/// <summary>
/// The state a <see cref="SidebarProvider"/> shares with everything inside it.
/// </summary>
internal interface ISidebarScope
{
    bool IsSidebarOpen { get; }

    bool IsMobile { get; }

    bool IsMobileOpen { get; }

    void ToggleSidebar();

    event EventHandler? SidebarStateChanged;
}

/// <summary>
/// A row inside a sidebar that has to know when the panel has shrunk to a rail.
/// </summary>
internal interface ISidebarRow
{
    void SetRailed(bool railed);
}

/// <summary>
/// Wraps the window's whole layout and owns the sidebar's open state, so a
/// trigger anywhere inside can toggle it and the content area can make room.
/// </summary>
/// <remarks>
/// It also decides when the layout is narrow enough to turn the sidebar into an
/// overlay. That is measured from this element's own width, not the window's, so
/// a provider inside a split pane behaves like a narrow window - which is what
/// the web library measures too.
/// </remarks>
public partial class SidebarProvider : ContentControl, ISidebarScope
{
    public SidebarProvider()
    {
        DefaultStyleKey = typeof(SidebarProvider);
        SizeChanged += OnSizeChanged;
        Loaded += OnLoaded;
    }

    public static readonly DependencyProperty IsSidebarOpenProperty = DependencyProperty.Register(
        nameof(IsSidebarOpen),
        typeof(bool),
        typeof(SidebarProvider),
        new PropertyMetadata(true, OnStateChanged));

    /// <summary>Whether the sidebar is open on a wide layout. Open by default.</summary>
    public bool IsSidebarOpen
    {
        get => (bool)GetValue(IsSidebarOpenProperty);
        set => SetValue(IsSidebarOpenProperty, value);
    }

    public static readonly DependencyProperty IsMobileOpenProperty = DependencyProperty.Register(
        nameof(IsMobileOpen),
        typeof(bool),
        typeof(SidebarProvider),
        new PropertyMetadata(false, OnStateChanged));

    /// <summary>
    /// Whether the overlay sidebar is showing on a narrow layout. Kept apart
    /// from <see cref="IsSidebarOpen"/> so closing the overlay does not also
    /// collapse the sidebar for when the window widens again.
    /// </summary>
    public bool IsMobileOpen
    {
        get => (bool)GetValue(IsMobileOpenProperty);
        set => SetValue(IsMobileOpenProperty, value);
    }

    public static readonly DependencyProperty BreakpointProperty = DependencyProperty.Register(
        nameof(Breakpoint),
        typeof(double),
        typeof(SidebarProvider),
        new PropertyMetadata(768d, OnBreakpointChanged));

    /// <summary>
    /// The width below which the sidebar becomes an overlay. 768 by default,
    /// matching the web library.
    /// </summary>
    public double Breakpoint
    {
        get => (double)GetValue(BreakpointProperty);
        set => SetValue(BreakpointProperty, value);
    }

    public static readonly DependencyProperty ShortcutKeyProperty = DependencyProperty.Register(
        nameof(ShortcutKey),
        typeof(VirtualKey),
        typeof(SidebarProvider),
        new PropertyMetadata(VirtualKey.B, OnShortcutChanged));

    /// <summary>
    /// The key that toggles the sidebar with Ctrl held. B by default; set it to
    /// <see cref="VirtualKey.None"/> to turn the shortcut off.
    /// </summary>
    public VirtualKey ShortcutKey
    {
        get => (VirtualKey)GetValue(ShortcutKeyProperty);
        set => SetValue(ShortcutKeyProperty, value);
    }

    public static readonly DependencyProperty IsMobileProperty = DependencyProperty.Register(
        nameof(IsMobile),
        typeof(bool),
        typeof(SidebarProvider),
        new PropertyMetadata(false, OnStateChanged));

    /// <summary>Whether the layout is currently narrow. Read-only in practice.</summary>
    public bool IsMobile
    {
        get => (bool)GetValue(IsMobileProperty);
        private set => SetValue(IsMobileProperty, value);
    }

    /// <summary>Raised whenever the open state, the overlay state or the width band changes.</summary>
    public event EventHandler? SidebarStateChanged;

    private static void OnStateChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var provider = (SidebarProvider)sender;
        provider.SidebarStateChanged?.Invoke(provider, EventArgs.Empty);
    }

    private static void OnBreakpointChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((SidebarProvider)sender).MeasureBand();
    }

    private static void OnShortcutChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((SidebarProvider)sender).ApplyShortcut();
    }

    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        ApplyShortcut();
        MeasureBand();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs args)
    {
        MeasureBand();
    }

    private void MeasureBand()
    {
        if (ActualWidth <= 0)
        {
            return;
        }

        IsMobile = ActualWidth < Breakpoint;
    }

    /// <summary>
    /// Ctrl plus the shortcut key. A keyboard accelerator rather than a window
    /// hook, so it works wherever focus is inside this provider and does not
    /// outlive it.
    /// </summary>
    private void ApplyShortcut()
    {
        KeyboardAccelerators.Clear();

        if (ShortcutKey == VirtualKey.None)
        {
            return;
        }

        var accelerator = new KeyboardAccelerator
        {
            Key = ShortcutKey,
            Modifiers = VirtualKeyModifiers.Control,
        };

        accelerator.Invoked += (_, invoked) =>
        {
            invoked.Handled = true;
            ToggleSidebar();
        };

        KeyboardAccelerators.Add(accelerator);
    }

    /// <summary>
    /// Opens or closes the sidebar. On a narrow layout that means the overlay;
    /// on a wide one, the panel itself.
    /// </summary>
    public void ToggleSidebar()
    {
        if (IsMobile)
        {
            IsMobileOpen = !IsMobileOpen;
            return;
        }

        IsSidebarOpen = !IsSidebarOpen;
    }

    /// <summary>The nearest enclosing provider, or null when there is none.</summary>
    internal static ISidebarScope? Find(DependencyObject node)
    {
        return VisualTreeWalk.Ancestor<ISidebarScope>(node);
    }
}

/// <summary>
/// The glass panel of navigation down one side of the window.
/// </summary>
/// <remarks>
/// <para>
/// A sidebar needs a <see cref="SidebarProvider"/> above it to collapse at all:
/// without one it is always open, as the web library's <c>collapsible="none"</c>
/// is. Inside a provider it answers the provider's state, the
/// <see cref="SidebarTrigger"/>, and Ctrl+B.
/// </para>
/// <para>
/// The arrow keys move between rows, Home and End jump to the ends, and in a
/// collapsible row Right and Left open and close it.
/// </para>
/// </remarks>
public partial class Sidebar : ContentControl
{
    private const string PanelPartName = "PART_Panel";
    private const string ScrimPartName = "PART_Scrim";
    private const string BarPartName = "PART_Bar";

    private ISidebarScope? _scope;
    private FrameworkElement? _panel;
    private UIElement? _scrim;

    public Sidebar()
    {
        DefaultStyleKey = typeof(Sidebar);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public static readonly DependencyProperty SideProperty = DependencyProperty.Register(
        nameof(Side),
        typeof(SidebarSide),
        typeof(Sidebar),
        new PropertyMetadata(SidebarSide.Start, OnLayoutChanged));

    /// <summary>Which edge the panel sits against.</summary>
    public SidebarSide Side
    {
        get => (SidebarSide)GetValue(SideProperty);
        set => SetValue(SideProperty, value);
    }

    public static readonly DependencyProperty CollapsibleProperty = DependencyProperty.Register(
        nameof(Collapsible),
        typeof(SidebarCollapsible),
        typeof(Sidebar),
        new PropertyMetadata(SidebarCollapsible.Offcanvas, OnLayoutChanged));

    /// <summary>What closing does: slide away, shrink to a rail, or nothing.</summary>
    public SidebarCollapsible Collapsible
    {
        get => (SidebarCollapsible)GetValue(CollapsibleProperty);
        set => SetValue(CollapsibleProperty, value);
    }

    public static readonly DependencyProperty SelectedValueProperty = DependencyProperty.Register(
        nameof(SelectedValue),
        typeof(string),
        typeof(Sidebar),
        new PropertyMetadata(null, OnSelectedValueChanged));

    /// <summary>
    /// Which row is the current one. A <see cref="SidebarMenuButton"/> or
    /// <see cref="SidebarMenuSubButton"/> with a matching <c>Value</c> shows as
    /// selected, so a page only has to set this one string.
    /// </summary>
    public string? SelectedValue
    {
        get => (string?)GetValue(SelectedValueProperty);
        set => SetValue(SelectedValueProperty, value);
    }

    /// <summary>Raised when a row is chosen.</summary>
    public event EventHandler<string>? SelectionChanged;

    /// <summary>
    /// Whether the panel is at its full width. False means closed: slid away
    /// under <see cref="SidebarCollapsible.Offcanvas"/>, or a rail under
    /// <see cref="SidebarCollapsible.Icon"/>.
    /// </summary>
    public bool IsExpanded =>
        Collapsible == SidebarCollapsible.None
        || _scope is null
        || (_scope.IsMobile ? _scope.IsMobileOpen : _scope.IsSidebarOpen);

    private static void OnLayoutChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((Sidebar)sender).ApplyState(animate: false);
    }

    private static void OnSelectedValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((Sidebar)sender).RefreshSelection();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_scrim is not null)
        {
            _scrim.Tapped -= OnScrimTapped;
        }

        _panel = GetTemplateChild(PanelPartName) as FrameworkElement;
        _scrim = GetTemplateChild(ScrimPartName) as UIElement;

        if (_scrim is not null)
        {
            _scrim.Tapped += OnScrimTapped;
        }

        ApplyState(animate: false);
    }

    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (_scope is null)
        {
            _scope = SidebarProvider.Find(this);

            if (_scope is not null)
            {
                _scope.SidebarStateChanged += OnScopeChanged;
            }
        }

        ApplyState(animate: false);
        RefreshSelection();
    }

    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        if (_scope is not null)
        {
            _scope.SidebarStateChanged -= OnScopeChanged;
            _scope = null;
        }
    }

    private void OnScopeChanged(object? sender, EventArgs args)
    {
        ApplyState(animate: true);
    }

    private void OnScrimTapped(object sender, TappedRoutedEventArgs args)
    {
        args.Handled = true;
        _scope?.ToggleSidebar();
    }

    /// <summary>
    /// Puts the panel where the current state says it should be and tells every
    /// row inside whether it has been reduced to a rail.
    /// </summary>
    private void ApplyState(bool animate)
    {
        var expanded = IsExpanded;
        var mobile = _scope?.IsMobile == true && Collapsible != SidebarCollapsible.None;
        var railed = !expanded && !mobile && Collapsible == SidebarCollapsible.Icon;

        VisualStateManager.GoToState(this, mobile ? "Overlay" : "Docked", animate);
        VisualStateManager.GoToState(this, Side == SidebarSide.End ? "SideEnd" : "SideStart", animate);
        VisualStateManager.GoToState(this, expanded ? "Expanded" : "Collapsed", animate);
        VisualStateManager.GoToState(this, railed ? "Railed" : "Full", animate);

        if (!mobile)
        {
            SidebarSlide.ToWidth(this, _panel, WantedWidth(expanded, mobile, railed), animate);
        }
        else
        {
            SidebarSlide.ToWidth(this, _panel, WantedWidth(expanded, mobile, railed), animate: false);
            SidebarSlide.Offstage(_panel, Side, !expanded, animate);
        }

        if (_scrim is not null)
        {
            _scrim.Visibility = mobile && expanded ? Visibility.Visible : Visibility.Collapsed;
        }

        foreach (var row in Rows())
        {
            row.SetRailed(railed);
        }
    }

    private double WantedWidth(bool expanded, bool mobile, bool railed)
    {
        if (mobile)
        {
            return ThemeTokens.Double(this, "GlisseSidebarWidthMobile", 280d);
        }

        if (expanded)
        {
            return ThemeTokens.Double(this, "GlisseSidebarWidth", 240d);
        }

        return railed ? ThemeTokens.Double(this, "GlisseSidebarWidthIcon", 50d) : 0d;
    }

    private IEnumerable<ISidebarRow> Rows()
    {
        return VisualTreeWalk.Descendants(this).OfType<ISidebarRow>();
    }

    /// <summary>
    /// Keyboard navigation between rows. The rows are gathered fresh each time,
    /// because a collapsed group's rows are not in the tree to be reached.
    /// </summary>
    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Handled)
        {
            return;
        }

        var step = e.Key switch
        {
            VirtualKey.Down => 1,
            VirtualKey.Up => -1,
            _ => 0,
        };

        var focusable = VisualTreeWalk
            .Descendants(this)
            .OfType<Control>()
            .Where(control => control is ISidebarRow && control.IsTabStop && control.Visibility == Visibility.Visible)
            .ToList();

        if (focusable.Count == 0)
        {
            return;
        }

        if (e.Key is VirtualKey.Home or VirtualKey.End)
        {
            focusable[e.Key == VirtualKey.Home ? 0 : ^1].Focus(FocusState.Keyboard);
            e.Handled = true;
            return;
        }

        if (step == 0)
        {
            return;
        }

        var current = focusable.FindIndex(control => control.FocusState != FocusState.Unfocused);

        if (current < 0)
        {
            return;
        }

        var next = Math.Clamp(current + step, 0, focusable.Count - 1);
        focusable[next].Focus(FocusState.Keyboard);
        e.Handled = true;
    }

    /// <summary>Called by a row when it is pressed.</summary>
    internal void Select(string value)
    {
        SelectedValue = value;
        SelectionChanged?.Invoke(this, value);

        // On a narrow layout the overlay has done its job once a destination
        // has been picked.
        if (_scope?.IsMobile == true && _scope.IsMobileOpen)
        {
            _scope.ToggleSidebar();
        }
    }

    private void RefreshSelection()
    {
        foreach (var row in VisualTreeWalk.Descendants(this).OfType<ISidebarSelectable>())
        {
            var selected = SelectedValue is not null && row.RowValue == SelectedValue;
            row.SetSelected(selected);

            if (selected && row is FrameworkElement element)
            {
                // After layout: a selection made before the panel has been
                // arranged has no position to scroll to yet.
                DispatcherQueue.TryEnqueue(
                    Microsoft.UI.Dispatching.DispatcherQueuePriority.Low,
                    () => Reveal(element));
            }
        }
    }

    /// <summary>
    /// Scrolls the panel's own list, and nothing else, until the current row
    /// is in sight. A place picked from somewhere other than the sidebar - a
    /// search, a link on a page - would otherwise be current out of view.
    /// </summary>
    /// <remarks>
    /// The framework's own bring-into-view is not used: it carries on up the
    /// tree and would scroll the page the sidebar is on as well.
    /// </remarks>
    private void Reveal(FrameworkElement row)
    {
        const double Clearance = 8d;

        var scroller = VisualTreeWalk.Ancestor<ScrollViewer>(row);

        if (scroller is null
            || scroller.ViewportHeight <= 0
            || !ReferenceEquals(VisualTreeWalk.Ancestor<Sidebar>(scroller), this))
        {
            return;
        }

        try
        {
            var top = row.TransformToVisual(scroller).TransformPoint(new Windows.Foundation.Point(0, 0)).Y;
            var bottom = top + row.ActualHeight;

            if (top < Clearance)
            {
                scroller.ChangeView(null, Math.Max(0d, scroller.VerticalOffset + top - Clearance), null);
            }
            else if (bottom > scroller.ViewportHeight - Clearance)
            {
                scroller.ChangeView(
                    null,
                    scroller.VerticalOffset + bottom - scroller.ViewportHeight + Clearance,
                    null);
            }
        }
        catch (Exception)
        {
            // The row left the tree between the selection and this pass.
        }
    }

    /// <summary>Re-reads which row is current. Call after adding rows in code.</summary>
    public void InvalidateSelection()
    {
        RefreshSelection();
        ApplyState(animate: false);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SidebarAutomationPeer(this);
    }

    private sealed partial class SidebarAutomationPeer : FrameworkElementAutomationPeer
    {
        internal SidebarAutomationPeer(Sidebar owner)
            : base(owner)
        {
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Tree;
        }
    }
}

/// <summary>A row that can be the sidebar's current one.</summary>
internal interface ISidebarSelectable
{
    string? RowValue { get; }

    void SetSelected(bool selected);
}

/// <summary>
/// How the panel moves: its width for a docked sidebar, its position for an
/// overlay.
/// </summary>
internal static class SidebarSlide
{
    /// <summary>
    /// The stylesheet's own timings. Opening takes longer than closing, which
    /// is what makes a sidebar feel like it is being drawn out rather than
    /// snapping about.
    /// </summary>
    private static readonly TimeSpan OpenDuration = TimeSpan.FromMilliseconds(450);
    private static readonly TimeSpan CloseDuration = TimeSpan.FromMilliseconds(330);

    internal static void ToWidth(FrameworkElement owner, FrameworkElement? panel, double width, bool animate)
    {
        if (panel is null)
        {
            return;
        }

        var opening = width > panel.ActualWidth;

        // The panel floats inside its column: css:lg-sidebar-width is the
        // panel, and the inset on either side of it is extra. A column only as
        // wide as the panel would cut the panel off by exactly that inset.
        var room = width > 0
            ? width + panel.Margin.Left + panel.Margin.Right
            : 0d;

        if (!animate || !SystemPreferences.AnimationsEnabled || panel.ActualWidth <= 0)
        {
            panel.Width = width;
            owner.Width = room;
            return;
        }

        Run(panel, "Width", panel.ActualWidth, width, opening);
        Run(owner, "Width", owner.ActualWidth, room, opening);
    }

    /// <summary>
    /// Slides an overlay panel clear of the window. Composition translation, so
    /// it costs no layout.
    /// </summary>
    internal static void Offstage(FrameworkElement? panel, SidebarSide side, bool away, bool animate)
    {
        if (panel is null)
        {
            return;
        }

        var distance = panel.ActualWidth > 0 ? panel.ActualWidth : panel.Width;

        if (double.IsNaN(distance))
        {
            distance = 280d;
        }

        var target = away
            ? (side == SidebarSide.End ? (float)distance : -(float)distance)
            : 0f;

        Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.SetIsTranslationEnabled(panel, true);
        var visual = Microsoft.UI.Xaml.Hosting.ElementCompositionPreview.GetElementVisual(panel);

        if (!animate || !SystemPreferences.AnimationsEnabled)
        {
            visual.Properties.InsertVector3("Translation", new System.Numerics.Vector3(target, 0f, 0f));
            return;
        }

        visual.StartAnimation(
            "Translation",
            Springs.Vector3(
                visual.Compositor,
                new System.Numerics.Vector3(target, 0f, 0f),
                Springs.OverlayCloseDamping,
                away ? Springs.OverlayClosePeriod : Springs.OverlayOpenPeriod));
    }

    private static void Run(FrameworkElement target, string property, double from, double to, bool opening)
    {
        var frames = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimationUsingKeyFrames
        {
            EnableDependentAnimation = true,
            Duration = opening ? OpenDuration : CloseDuration,
        };

        frames.KeyFrames.Add(new Microsoft.UI.Xaml.Media.Animation.DiscreteDoubleKeyFrame
        {
            KeyTime = TimeSpan.Zero,
            Value = from,
        });

        frames.KeyFrames.Add(new Microsoft.UI.Xaml.Media.Animation.SplineDoubleKeyFrame
        {
            KeyTime = opening ? OpenDuration : CloseDuration,
            Value = to,
            KeySpline = new Microsoft.UI.Xaml.Media.Animation.KeySpline
            {
                ControlPoint1 = opening
                    ? new Windows.Foundation.Point(0.25, 0.8)
                    : new Windows.Foundation.Point(0.15, 0.75),
                ControlPoint2 = opening
                    ? new Windows.Foundation.Point(0.3, 1)
                    : new Windows.Foundation.Point(0.25, 1),
            },
        });

        Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTarget(frames, target);
        Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTargetProperty(frames, property);

        var storyboard = new Microsoft.UI.Xaml.Media.Animation.Storyboard();
        storyboard.Children.Add(frames);
        storyboard.Completed += (_, _) => target.SetValue(
            property == "Width" ? FrameworkElement.WidthProperty : FrameworkElement.HeightProperty,
            to);
        storyboard.Begin();
    }
}

/// <summary>The button that opens and closes the sidebar.</summary>
public partial class SidebarTrigger : Microsoft.UI.Xaml.Controls.Button
{
    private ISidebarScope? _scope;

    public SidebarTrigger()
    {
        DefaultStyleKey = typeof(SidebarTrigger);
        AutomationProperties.SetName(this, "Toggle sidebar");
        Click += OnClick;
        Loaded += (_, _) => _scope = SidebarProvider.Find(this);
    }

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(object),
        typeof(SidebarTrigger),
        new PropertyMetadata(null));

    /// <summary>Left unset, a panel glyph.</summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        Icon ??= new FontIcon { Glyph = "", FontSize = 16 };
    }

    private void OnClick(object sender, RoutedEventArgs args)
    {
        (_scope ??= SidebarProvider.Find(this))?.ToggleSidebar();
    }
}

/// <summary>The window's main area, beside the sidebar.</summary>
public partial class SidebarInset : ContentControl
{
    public SidebarInset()
    {
        DefaultStyleKey = typeof(SidebarInset);
    }
}

/// <summary>The strip at the top of the panel: a product name, an account.</summary>
public partial class SidebarHeader : ContentControl
{
    public SidebarHeader()
    {
        DefaultStyleKey = typeof(SidebarHeader);
    }
}

/// <summary>The scrolling middle of the panel, where the groups go.</summary>
public partial class SidebarContent : ContentControl
{
    public SidebarContent()
    {
        DefaultStyleKey = typeof(SidebarContent);
    }
}

/// <summary>The strip at the bottom of the panel.</summary>
public partial class SidebarFooter : ContentControl
{
    public SidebarFooter()
    {
        DefaultStyleKey = typeof(SidebarFooter);
    }
}

/// <summary>A hairline between groups.</summary>
public partial class SidebarSeparator : Control
{
    public SidebarSeparator()
    {
        DefaultStyleKey = typeof(SidebarSeparator);
        IsTabStop = false;
        AutomationProperties.SetAccessibilityView(this, AccessibilityView.Raw);
    }
}

/// <summary>
/// A labelled group of rows, optionally one that folds away.
/// </summary>
public partial class SidebarGroup : ContentControl, ISidebarRow
{
    private const string LabelPartName = "PART_Label";
    private const string BodyPartName = "PART_Body";
    private const string HeadingPartName = "PART_Heading";

    private ButtonBase? _label;
    private FrameworkElement? _body;
    private FrameworkElement? _heading;
    private bool _railed;

    public SidebarGroup()
    {
        DefaultStyleKey = typeof(SidebarGroup);
    }

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label),
        typeof(object),
        typeof(SidebarGroup),
        new PropertyMetadata(null, OnChromeChanged));

    /// <summary>The small heading above the rows.</summary>
    public object? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public static readonly DependencyProperty ActionProperty = DependencyProperty.Register(
        nameof(Action),
        typeof(object),
        typeof(SidebarGroup),
        new PropertyMetadata(null, OnChromeChanged));

    /// <summary>One control at the far end of the heading, such as an add button.</summary>
    public object? Action
    {
        get => GetValue(ActionProperty);
        set => SetValue(ActionProperty, value);
    }

    public static readonly DependencyProperty IsCollapsibleProperty = DependencyProperty.Register(
        nameof(IsCollapsible),
        typeof(bool),
        typeof(SidebarGroup),
        new PropertyMetadata(false, OnChromeChanged));

    /// <summary>Whether the heading folds the group away. Off by default.</summary>
    public bool IsCollapsible
    {
        get => (bool)GetValue(IsCollapsibleProperty);
        set => SetValue(IsCollapsibleProperty, value);
    }

    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
        nameof(IsExpanded),
        typeof(bool),
        typeof(SidebarGroup),
        new PropertyMetadata(true, OnIsExpandedChanged));

    /// <summary>Open by default, as in the web library.</summary>
    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    private static void OnChromeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((SidebarGroup)sender).UpdateChrome();
    }

    private static void OnIsExpandedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var group = (SidebarGroup)sender;
        group.ApplyExpansion(animate: true);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_label is not null)
        {
            _label.Click -= OnLabelClick;
        }

        _label = GetTemplateChild(LabelPartName) as ButtonBase;
        _body = GetTemplateChild(BodyPartName) as FrameworkElement;
        _heading = GetTemplateChild(HeadingPartName) as FrameworkElement;

        if (_label is not null)
        {
            _label.Click += OnLabelClick;
        }

        UpdateChrome();
        ApplyExpansion(animate: false);
        ApplyRail();
    }

    /// <summary>
    /// On a rail there is no room for a heading, and a heading cut off after
    /// three letters is worse than none: the rows close up and their icons
    /// carry the grouping.
    /// </summary>
    void ISidebarRow.SetRailed(bool railed)
    {
        _railed = railed;
        ApplyRail();
    }

    private void ApplyRail()
    {
        if (_heading is not null)
        {
            _heading.Visibility = _railed ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    private void UpdateChrome()
    {
        VisualStateManager.GoToState(this, Label is null ? "NoLabel" : "WithLabel", true);
        VisualStateManager.GoToState(this, Action is null ? "NoAction" : "WithAction", true);
        VisualStateManager.GoToState(this, IsCollapsible ? "Collapsible" : "Fixed", true);

        if (_label is not null)
        {
            _label.IsTabStop = IsCollapsible;
            _label.IsHitTestVisible = IsCollapsible;
        }
    }

    private void ApplyExpansion(bool animate)
    {
        var open = !IsCollapsible || IsExpanded;

        VisualStateManager.GoToState(this, open ? "Expanded" : "Collapsed", animate);

        if (_body is not null)
        {
            Collapse.Apply(_body, open, animate);
        }

        if (_label is not null)
        {
            AutomationProperties.SetName(_label, Label as string ?? string.Empty);
        }
    }

    private void OnLabelClick(object sender, RoutedEventArgs args)
    {
        if (IsCollapsible)
        {
            IsExpanded = !IsExpanded;
        }
    }
}

/// <summary>The rows of a group. Add <see cref="SidebarMenuItem"/>s to it.</summary>
public partial class SidebarMenu : ItemsControl
{
    public SidebarMenu()
    {
        DefaultStyleKey = typeof(SidebarMenu);
        AutomationProperties.SetAccessibilityView(this, AccessibilityView.Content);
    }
}

/// <summary>One row, with an optional nested menu under it.</summary>
public partial class SidebarMenuItem : ContentControl
{
    private const string DisclosurePartName = "PART_Disclosure";
    private const string SubPartName = "PART_Sub";

    private ButtonBase? _disclosure;
    private FrameworkElement? _sub;

    public SidebarMenuItem()
    {
        DefaultStyleKey = typeof(SidebarMenuItem);
    }

    public static readonly DependencyProperty SubMenuProperty = DependencyProperty.Register(
        nameof(SubMenu),
        typeof(object),
        typeof(SidebarMenuItem),
        new PropertyMetadata(null, OnChromeChanged));

    /// <summary>The nested rows, usually a <see cref="SidebarMenuSub"/>.</summary>
    public object? SubMenu
    {
        get => GetValue(SubMenuProperty);
        set => SetValue(SubMenuProperty, value);
    }

    public static readonly DependencyProperty TrailingProperty = DependencyProperty.Register(
        nameof(Trailing),
        typeof(object),
        typeof(SidebarMenuItem),
        new PropertyMetadata(null, OnChromeChanged));

    /// <summary>
    /// What sits at the end of the row: a <see cref="SidebarMenuBadge"/>, a
    /// <see cref="SidebarMenuAction"/>, or both.
    /// </summary>
    public object? Trailing
    {
        get => GetValue(TrailingProperty);
        set => SetValue(TrailingProperty, value);
    }

    public static readonly DependencyProperty IsCollapsibleProperty = DependencyProperty.Register(
        nameof(IsCollapsible),
        typeof(bool),
        typeof(SidebarMenuItem),
        new PropertyMetadata(false, OnChromeChanged));

    /// <summary>Whether the nested rows fold away behind a chevron.</summary>
    public bool IsCollapsible
    {
        get => (bool)GetValue(IsCollapsibleProperty);
        set => SetValue(IsCollapsibleProperty, value);
    }

    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
        nameof(IsExpanded),
        typeof(bool),
        typeof(SidebarMenuItem),
        new PropertyMetadata(true, OnIsExpandedChanged));

    /// <summary>Open by default, as in the web library.</summary>
    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    private static void OnChromeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((SidebarMenuItem)sender).UpdateChrome();
    }

    private static void OnIsExpandedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((SidebarMenuItem)sender).ApplyExpansion(animate: true);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_disclosure is not null)
        {
            _disclosure.Click -= OnDisclosureClick;
        }

        _disclosure = GetTemplateChild(DisclosurePartName) as ButtonBase;
        _sub = GetTemplateChild(SubPartName) as FrameworkElement;

        if (_disclosure is not null)
        {
            _disclosure.Click += OnDisclosureClick;
            // The chevron is reachable through the row, so it does not take a
            // tab stop of its own.
            _disclosure.IsTabStop = false;
            AutomationProperties.SetName(_disclosure, "Expand");
        }

        UpdateChrome();
        ApplyExpansion(animate: false);
    }

    private void UpdateChrome()
    {
        VisualStateManager.GoToState(this, SubMenu is null ? "NoSub" : "WithSub", true);
        VisualStateManager.GoToState(this, Trailing is null ? "NoTrailing" : "WithTrailing", true);
        VisualStateManager.GoToState(this, IsCollapsible ? "Collapsible" : "Fixed", true);
    }

    private void ApplyExpansion(bool animate)
    {
        var open = !IsCollapsible || IsExpanded;
        VisualStateManager.GoToState(this, open ? "Expanded" : "Collapsed", animate);

        if (_sub is not null)
        {
            Collapse.Apply(_sub, open, animate);
        }
    }

    private void OnDisclosureClick(object sender, RoutedEventArgs args)
    {
        Toggle();
    }

    /// <summary>Folds the nested rows away, or brings them back.</summary>
    internal void Toggle()
    {
        if (IsCollapsible)
        {
            IsExpanded = !IsExpanded;
        }
    }
}

/// <summary>A row in the sidebar: a destination, or a fold.</summary>
public partial class SidebarMenuButton : Microsoft.UI.Xaml.Controls.Primitives.ButtonBase, ISidebarRow, ISidebarSelectable
{
    private bool _railed;

    public SidebarMenuButton()
    {
        DefaultStyleKey = typeof(SidebarMenuButton);
        Click += OnClick;
    }

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(object),
        typeof(SidebarMenuButton),
        new PropertyMetadata(null, OnVisualChanged));

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
        nameof(IsActive),
        typeof(bool),
        typeof(SidebarMenuButton),
        new PropertyMetadata(false, OnVisualChanged));

    /// <summary>
    /// Whether this is the current destination. Set it directly, or leave it to
    /// the sidebar's <see cref="Sidebar.SelectedValue"/>.
    /// </summary>
    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(string),
        typeof(SidebarMenuButton),
        new PropertyMetadata(null));

    /// <summary>What pressing the row selects on the sidebar.</summary>
    public string? Value
    {
        get => (string?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size),
        typeof(SidebarRowSize),
        typeof(SidebarMenuButton),
        new PropertyMetadata(SidebarRowSize.Default, OnVisualChanged));

    /// <summary>How tall the row is: 24, 30 or 46 px.</summary>
    public SidebarRowSize Size
    {
        get => (SidebarRowSize)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    public static readonly DependencyProperty TooltipProperty = DependencyProperty.Register(
        nameof(Tooltip),
        typeof(object),
        typeof(SidebarMenuButton),
        new PropertyMetadata(null, OnVisualChanged));

    /// <summary>
    /// What to show beside the icon once the panel has shrunk to a rail and the
    /// label is gone. Without it a railed row says nothing on hover.
    /// </summary>
    public object? Tooltip
    {
        get => GetValue(TooltipProperty);
        set => SetValue(TooltipProperty, value);
    }

    string? ISidebarSelectable.RowValue => Value;

    void ISidebarSelectable.SetSelected(bool selected)
    {
        if (Value is not null)
        {
            IsActive = selected;
        }
    }

    void ISidebarRow.SetRailed(bool railed)
    {
        _railed = railed;
        UpdateStates();
    }

    private static void OnVisualChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((SidebarMenuButton)sender).UpdateStates();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateStates();
    }

    private void UpdateStates()
    {
        VisualStateManager.GoToState(this, IsActive ? "Active" : "Inactive", true);
        VisualStateManager.GoToState(this, Icon is null ? "NoIcon" : "WithIcon", true);
        VisualStateManager.GoToState(this, _railed ? "Railed" : "Full", true);
        VisualStateManager.GoToState(
            this,
            Size switch
            {
                SidebarRowSize.Small => "SizeSmall",
                SidebarRowSize.Large => "SizeLarge",
                _ => "SizeDefault",
            },
            true);

        // The tooltip only earns its place once the label has gone.
        ToolTipService.SetToolTip(this, _railed ? Tooltip : null);
    }

    private void OnClick(object sender, RoutedEventArgs args)
    {
        if (Value is not null)
        {
            VisualTreeWalk.Ancestor<Sidebar>(this)?.Select(Value);
            return;
        }

        // A row with no destination in a collapsible item is the fold itself.
        VisualTreeWalk.Ancestor<SidebarMenuItem>(this)?.Toggle();
    }

    /// <summary>Right opens the fold this row belongs to; Left closes it.</summary>
    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Handled || e.Key is not (VirtualKey.Right or VirtualKey.Left))
        {
            return;
        }

        var item = VisualTreeWalk.Ancestor<SidebarMenuItem>(this);

        if (item is null || !item.IsCollapsible)
        {
            return;
        }

        item.IsExpanded = e.Key == VirtualKey.Right;
        e.Handled = true;
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SidebarMenuButtonAutomationPeer(this);
    }

    private sealed partial class SidebarMenuButtonAutomationPeer
        : FrameworkElementAutomationPeer, ISelectionItemProvider
    {
        private readonly SidebarMenuButton _owner;

        internal SidebarMenuButtonAutomationPeer(SidebarMenuButton owner)
            : base(owner)
        {
            _owner = owner;
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.TreeItem;
        }

        protected override object GetPatternCore(PatternInterface patternInterface)
        {
            return patternInterface == PatternInterface.SelectionItem
                ? this
                : base.GetPatternCore(patternInterface);
        }

        public bool IsSelected => _owner.IsActive;

        public IRawElementProviderSimple? SelectionContainer
        {
            get
            {
                var sidebar = VisualTreeWalk.Ancestor<Sidebar>(_owner);

                if (sidebar is null)
                {
                    return null;
                }

                var peer = FrameworkElementAutomationPeer.FromElement(sidebar);
                return peer is null ? null : ProviderFromPeer(peer);
            }
        }

        public void AddToSelection() => Select();

        public void RemoveFromSelection()
        {
            // A sidebar always has a current row, so a row cannot deselect
            // itself; picking another one is what changes the selection.
        }

        public void Select()
        {
            if (_owner.Value is not null)
            {
                VisualTreeWalk.Ancestor<Sidebar>(_owner)?.Select(_owner.Value);
            }
        }
    }
}

/// <summary>A small button at the end of a row: rename, remove, add.</summary>
public partial class SidebarMenuAction : Microsoft.UI.Xaml.Controls.Button, ISidebarRow
{
    public SidebarMenuAction()
    {
        DefaultStyleKey = typeof(SidebarMenuAction);
    }

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(object),
        typeof(SidebarMenuAction),
        new PropertyMetadata(null));

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public static readonly DependencyProperty ShowOnHoverProperty = DependencyProperty.Register(
        nameof(ShowOnHover),
        typeof(bool),
        typeof(SidebarMenuAction),
        new PropertyMetadata(false));

    /// <summary>
    /// Keeps the button out of sight until the row is hovered or something in
    /// it has focus, so a long list stays quiet.
    /// </summary>
    public bool ShowOnHover
    {
        get => (bool)GetValue(ShowOnHoverProperty);
        set => SetValue(ShowOnHoverProperty, value);
    }

    void ISidebarRow.SetRailed(bool railed)
    {
        // There is no room for an action on a rail.
        Visibility = railed ? Visibility.Collapsed : Visibility.Visible;
    }
}

/// <summary>A count at the end of a row.</summary>
public partial class SidebarMenuBadge : ContentControl, ISidebarRow
{
    public SidebarMenuBadge()
    {
        DefaultStyleKey = typeof(SidebarMenuBadge);
        IsTabStop = false;
    }

    void ISidebarRow.SetRailed(bool railed)
    {
        Visibility = railed ? Visibility.Collapsed : Visibility.Visible;
    }
}

/// <summary>The nested rows under an item.</summary>
public partial class SidebarMenuSub : ItemsControl
{
    public SidebarMenuSub()
    {
        DefaultStyleKey = typeof(SidebarMenuSub);
    }
}

/// <summary>One nested row.</summary>
public partial class SidebarMenuSubItem : ContentControl
{
    public SidebarMenuSubItem()
    {
        DefaultStyleKey = typeof(SidebarMenuSubItem);
    }
}

/// <summary>A destination inside a nested menu.</summary>
public partial class SidebarMenuSubButton
    : Microsoft.UI.Xaml.Controls.Button, ISidebarRow, ISidebarSelectable
{
    public SidebarMenuSubButton()
    {
        DefaultStyleKey = typeof(SidebarMenuSubButton);
        Click += OnClick;
    }

    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
        nameof(IsActive),
        typeof(bool),
        typeof(SidebarMenuSubButton),
        new PropertyMetadata(false, OnVisualChanged));

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(string),
        typeof(SidebarMenuSubButton),
        new PropertyMetadata(null));

    public string? Value
    {
        get => (string?)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    string? ISidebarSelectable.RowValue => Value;

    void ISidebarSelectable.SetSelected(bool selected)
    {
        if (Value is not null)
        {
            IsActive = selected;
        }
    }

    void ISidebarRow.SetRailed(bool railed)
    {
        // A nested row has no icon to fall back on, so a rail hides it with
        // the sub-menu it belongs to.
        Visibility = railed ? Visibility.Collapsed : Visibility.Visible;
    }

    private static void OnVisualChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((SidebarMenuSubButton)sender).UpdateStates();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateStates();
    }

    private void UpdateStates()
    {
        VisualStateManager.GoToState(this, IsActive ? "Active" : "Inactive", true);
    }

    private void OnClick(object sender, RoutedEventArgs args)
    {
        if (Value is not null)
        {
            VisualTreeWalk.Ancestor<Sidebar>(this)?.Select(Value);
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SidebarMenuSubButtonAutomationPeer(this);
    }

    private sealed partial class SidebarMenuSubButtonAutomationPeer : ButtonAutomationPeer
    {
        internal SidebarMenuSubButtonAutomationPeer(SidebarMenuSubButton owner)
            : base(owner)
        {
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.TreeItem;
        }
    }
}
