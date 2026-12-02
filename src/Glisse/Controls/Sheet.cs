using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;

namespace Glisse.Controls;

/// <summary>
/// A panel of glass that rises from the bottom of the window and can be dragged
/// between heights, as an iOS sheet does.
/// </summary>
/// <remarks>
/// <para>
/// With no <see cref="SnapPoints"/> the sheet is as tall as its content and has
/// one resting place. Give it snap points - least first, as fractions of the
/// window's height or as pixel amounts above 1 - and it rests at each in turn,
/// draggable between them and dismissible off the bottom.
/// </para>
/// <para>
/// The drag lives on the bar and the handle, not on the body. The web library
/// can tell a pull on scrolling content from a pull on the sheet by watching
/// the scroll position; here the body's own scrolling takes the gesture first,
/// so the bar is the grip. The handle is also a button when there is more than
/// one height, which steps up through them, so the sheet can be resized from
/// the keyboard.
/// </para>
/// </remarks>
public partial class Sheet : ContentControl
{
    private const string PopupPartName = "PART_Popup";
    private const string RootPartName = "PART_Root";
    private const string ScrimPartName = "PART_Scrim";
    private const string CardPartName = "PART_Card";
    private const string BarPartName = "PART_Bar";
    private const string HandlePartName = "PART_Handle";
    private const string CloseButtonPartName = "PART_CloseButton";

    /// <summary>How far past the bottom edge the sheet is parked when closed.</summary>
    private const double Tail = 48;

    /// <summary>A flick: px per millisecond past which the sheet changes stop.</summary>
    private const double Flick = 0.4;

    /// <summary>
    /// How far down from the lowest stop, as a fraction of the way to closed, a
    /// slow release still dismisses the sheet.
    /// </summary>
    private const double CloseFraction = 0.25;

    /// <summary>How far the sheet can be pulled past its tallest stop.</summary>
    private const double Overpull = 64;

    private readonly OverlayController _overlay;

    private Popup? _popup;
    private FrameworkElement? _root;
    private FrameworkElement? _card;
    private FrameworkElement? _bar;
    private UIElement? _scrim;
    private ButtonBase? _handle;
    private ButtonBase? _closeButton;

    /// <summary>Each stop's translation, tallest (0) last.</summary>
    private double[] _rests = [0d];

    private double _closedOffset;
    private double _dragStart;
    private double _offset;
    private bool _closing;
    private bool _dragging;

    public Sheet()
    {
        DefaultStyleKey = typeof(Sheet);

        SnapPoints = new ObservableCollection<double>();
        SnapPoints.CollectionChanged += OnSnapPointsChanged;

        _overlay = new OverlayController(this);
        _overlay.DismissRequested += (_, _) => RequestClose();

        SizeChanged += (_, _) => Remeasure(settle: true);
    }

    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.Register(
        nameof(IsOpen),
        typeof(bool),
        typeof(Sheet),
        new PropertyMetadata(false, OnIsOpenChanged));

    /// <summary>Whether the sheet is showing. Set it to open or close.</summary>
    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(object),
        typeof(Sheet),
        new PropertyMetadata(null, OnChromeChanged));

    /// <summary>Centred in the bar. Also names the sheet.</summary>
    public object? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public static readonly DependencyProperty ActionProperty = DependencyProperty.Register(
        nameof(Action),
        typeof(object),
        typeof(Sheet),
        new PropertyMetadata(null, OnChromeChanged));

    /// <summary>One control in the bar's far corner. The close button then moves near.</summary>
    public object? Action
    {
        get => GetValue(ActionProperty);
        set => SetValue(ActionProperty, value);
    }

    public static readonly DependencyProperty ShowHandleProperty = DependencyProperty.Register(
        nameof(ShowHandle),
        typeof(bool),
        typeof(Sheet),
        new PropertyMetadata(true, OnChromeChanged));

    /// <summary>The grab bar across the top. On by default.</summary>
    public bool ShowHandle
    {
        get => (bool)GetValue(ShowHandleProperty);
        set => SetValue(ShowHandleProperty, value);
    }

    public static readonly DependencyProperty ShowCloseButtonProperty = DependencyProperty.Register(
        nameof(ShowCloseButton),
        typeof(bool),
        typeof(Sheet),
        new PropertyMetadata(false, OnChromeChanged));

    /// <summary>Off by default, unlike <see cref="Modal"/>: a sheet is dragged away.</summary>
    public bool ShowCloseButton
    {
        get => (bool)GetValue(ShowCloseButtonProperty);
        set => SetValue(ShowCloseButtonProperty, value);
    }

    public static readonly DependencyProperty IsDismissibleProperty = DependencyProperty.Register(
        nameof(IsDismissible),
        typeof(bool),
        typeof(Sheet),
        new PropertyMetadata(true, OnIsDismissibleChanged));

    /// <summary>
    /// Set false and the sheet cannot be dragged off the bottom, pressed away,
    /// or closed with Escape.
    /// </summary>
    public bool IsDismissible
    {
        get => (bool)GetValue(IsDismissibleProperty);
        set => SetValue(IsDismissibleProperty, value);
    }

    public static readonly DependencyProperty IsFullWidthProperty = DependencyProperty.Register(
        nameof(IsFullWidth),
        typeof(bool),
        typeof(Sheet),
        new PropertyMetadata(false, OnChromeChanged));

    /// <summary>
    /// Runs the sheet to both edges of the window, with its bottom corners
    /// square, instead of floating it inset with every corner rounded.
    /// </summary>
    public bool IsFullWidth
    {
        get => (bool)GetValue(IsFullWidthProperty);
        set => SetValue(IsFullWidthProperty, value);
    }

    public static readonly DependencyProperty SnapPointsProperty = DependencyProperty.Register(
        nameof(SnapPoints),
        typeof(ObservableCollection<double>),
        typeof(Sheet),
        new PropertyMetadata(null));

    /// <summary>
    /// The heights the sheet rests at, least first. A value of 1 or less is a
    /// fraction of the window's height; anything above 1 is a number of pixels.
    /// Leave it empty and the sheet is as tall as its content.
    /// </summary>
    public ObservableCollection<double> SnapPoints
    {
        get => (ObservableCollection<double>)GetValue(SnapPointsProperty);
        set => SetValue(SnapPointsProperty, value);
    }

    public static readonly DependencyProperty ActiveSnapIndexProperty = DependencyProperty.Register(
        nameof(ActiveSnapIndex),
        typeof(int),
        typeof(Sheet),
        new PropertyMetadata(0, OnActiveSnapIndexChanged));

    /// <summary>
    /// Which snap point the sheet is resting at. Set it to move the sheet; read
    /// it after a drag to see where it came to rest.
    /// </summary>
    public int ActiveSnapIndex
    {
        get => (int)GetValue(ActiveSnapIndexProperty);
        set => SetValue(ActiveSnapIndexProperty, value);
    }

    public static readonly DependencyProperty FadeFromIndexProperty = DependencyProperty.Register(
        nameof(FadeFromIndex),
        typeof(int),
        typeof(Sheet),
        new PropertyMetadata(-1));

    /// <summary>
    /// The snap point from which the page behind starts to dim. -1, the
    /// default, dims only at the tallest; 0 dims at every height.
    /// </summary>
    public int FadeFromIndex
    {
        get => (int)GetValue(FadeFromIndexProperty);
        set => SetValue(FadeFromIndexProperty, value);
    }

    /// <summary>Raised when the sheet is asked to close. Handle it to veto.</summary>
    public event EventHandler<DialogClosingEventArgs>? Closing;

    /// <summary>Raised once the sheet has finished closing.</summary>
    public event EventHandler? Closed;

    /// <summary>Raised when a drag or the handle settles the sheet somewhere new.</summary>
    public event EventHandler<int>? ActiveSnapIndexChanged;

    private static void OnIsOpenChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var sheet = (Sheet)sender;

        if ((bool)args.NewValue)
        {
            sheet.Show();
        }
        else
        {
            sheet.Hide();
        }
    }

    private static void OnIsDismissibleChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((Sheet)sender)._overlay.IsDismissible = (bool)args.NewValue;
    }

    private static void OnChromeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((Sheet)sender).UpdateChrome();
    }

    private static void OnActiveSnapIndexChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var sheet = (Sheet)sender;

        if (!sheet._dragging && sheet._overlay.IsOpen)
        {
            sheet.SettleAt(sheet.ClampIndex((int)args.NewValue), thrown: false);
        }
    }

    private void OnSnapPointsChanged(object? sender, NotifyCollectionChangedEventArgs args)
    {
        Remeasure(settle: true);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_handle is not null)
        {
            _handle.Click -= OnHandleClick;
        }

        if (_closeButton is not null)
        {
            _closeButton.Click -= OnCloseClick;
        }

        if (_bar is not null)
        {
            _bar.ManipulationStarted -= OnDragStarted;
            _bar.ManipulationDelta -= OnDragDelta;
            _bar.ManipulationCompleted -= OnDragCompleted;
        }

        _popup = GetTemplateChild(PopupPartName) as Popup;
        _root = GetTemplateChild(RootPartName) as FrameworkElement;
        _card = GetTemplateChild(CardPartName) as FrameworkElement;
        _bar = GetTemplateChild(BarPartName) as FrameworkElement;
        _scrim = GetTemplateChild(ScrimPartName) as UIElement;
        _handle = GetTemplateChild(HandlePartName) as ButtonBase;
        _closeButton = GetTemplateChild(CloseButtonPartName) as ButtonBase;

        if (_handle is not null)
        {
            _handle.Click += OnHandleClick;
        }

        if (_closeButton is not null)
        {
            _closeButton.Click += OnCloseClick;
        }

        if (_bar is not null)
        {
            _bar.ManipulationMode = ManipulationModes.TranslateY | ManipulationModes.TranslateInertia;
            _bar.ManipulationStarted += OnDragStarted;
            _bar.ManipulationDelta += OnDragDelta;
            _bar.ManipulationCompleted += OnDragCompleted;
        }

        if (_card is not null)
        {
            ElementCompositionPreview.SetIsTranslationEnabled(_card, true);
        }

        _overlay.Attach(_popup, _root, _scrim);
        _overlay.IsDismissible = IsDismissible;

        UpdateChrome();

        if (IsOpen)
        {
            Show();
        }
    }

    private void UpdateChrome()
    {
        var hasBar = Title is not null || Action is not null || ShowCloseButton || ShowHandle;

        VisualStateManager.GoToState(this, hasBar ? "WithBar" : "NoBar", true);
        VisualStateManager.GoToState(this, ShowHandle ? "HandleShown" : "HandleHidden", true);
        VisualStateManager.GoToState(this, ShowCloseButton ? "CloseShown" : "CloseHidden", true);
        VisualStateManager.GoToState(this, IsFullWidth ? "FullWidth" : "Inset", true);

        // With an action in the far corner the close button moves to the near
        // one. Set directly, not through a visual state: a state setter cannot
        // carry an attached property, and silently does nothing if given one.
        if (_closeButton is not null)
        {
            Grid.SetColumn(_closeButton, Action is null ? 2 : 0);
        }

        if (_handle is not null)
        {
            // With one height there is nothing to step through, so the handle
            // is decoration: it keeps its look but leaves the tab order.
            var interactive = SnapPoints.Count > 1;
            _handle.IsTabStop = interactive;
            _handle.IsHitTestVisible = interactive;
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetAccessibilityView(
                _handle,
                interactive ? AccessibilityView.Content : AccessibilityView.Raw);
        }
    }

    /// <summary>
    /// Works out the panel's height and where each stop sits. The panel is as
    /// tall as the tallest stop, and the lower stops are reached by pushing it
    /// down rather than by resizing it, which is what lets a drag be a single
    /// composition translation instead of a layout pass per frame.
    /// </summary>
    private void Remeasure(bool settle)
    {
        var windowHeight = _overlay.WindowSize.Height;

        if (_card is null || windowHeight <= 0)
        {
            return;
        }

        if (SnapPoints.Count == 0)
        {
            _card.Height = double.NaN;
            _rests = [0d];
        }
        else
        {
            var heights = SnapPoints
                .Select(point => point <= 1d ? point * windowHeight : point)
                .Select(height => Math.Clamp(height, 0d, windowHeight))
                .OrderBy(height => height)
                .ToArray();

            var tallest = heights[^1];
            _card.Height = tallest;
            _rests = heights.Select(height => tallest - height).ToArray();
        }

        var panelHeight = SnapPoints.Count == 0
            ? (_card.ActualHeight > 0 ? _card.ActualHeight : _card.DesiredSize.Height)
            : _card.Height;

        _closedOffset = panelHeight + Tail;

        if (settle && _overlay.IsOpen && !_dragging)
        {
            SettleAt(ClampIndex(ActiveSnapIndex), thrown: false);
        }
    }

    private int ClampIndex(int index) => Math.Clamp(index, 0, _rests.Length - 1);

    private void Show()
    {
        _closing = false;
        _overlay.NoteStackPosition();

        if (!_overlay.Open())
        {
            return;
        }

        VisualStateManager.GoToState(this, _overlay.IsOverAnother ? "Stacked" : "Alone", false);

        // Measure against the window we have just been given, then come up from
        // below it.
        _card?.UpdateLayout();
        Remeasure(settle: false);

        SetOffset(_closedOffset);
        SettleAt(ClampIndex(ActiveSnapIndex), thrown: false);
    }

    private void Hide()
    {
        if (!_overlay.IsOpen || _closing)
        {
            return;
        }

        _closing = true;
        SpringTo(_closedOffset, Springs.SheetSettleDamping, Settle);
    }

    private void Settle()
    {
        _closing = false;
        _overlay.Close();
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void OnCloseClick(object sender, RoutedEventArgs args)
    {
        IsOpen = false;
    }

    /// <summary>
    /// The handle steps up a height each press and wraps round from the
    /// tallest, so the sheet is fully resizable without a pointer.
    /// </summary>
    private void OnHandleClick(object sender, RoutedEventArgs args)
    {
        if (_rests.Length <= 1)
        {
            return;
        }

        var next = ActiveSnapIndex + 1;
        ActiveSnapIndex = next >= _rests.Length ? 0 : next;
    }

    private void OnDragStarted(object sender, ManipulationStartedRoutedEventArgs args)
    {
        _dragging = true;
        _dragStart = _offset;
    }

    private void OnDragDelta(object sender, ManipulationDeltaRoutedEventArgs args)
    {
        if (!_dragging)
        {
            return;
        }

        var wanted = _dragStart + args.Cumulative.Translation.Y;
        SetOffset(Resist(wanted), animate: false);
    }

    /// <summary>
    /// Keeps the sheet from being pulled clean off its stops: past the tallest
    /// it is held back more and more, and past the lowest too when there is
    /// nowhere to be dismissed to.
    /// </summary>
    private double Resist(double wanted)
    {
        var tallest = _rests[^1];
        var lowest = _rests[0];

        if (wanted < tallest)
        {
            var over = tallest - wanted;
            return tallest - (over / (1d + (over / Overpull)));
        }

        if (wanted > lowest && !IsDismissible)
        {
            var over = wanted - lowest;
            return lowest + (over / (1d + (over / Overpull)));
        }

        return wanted;
    }

    private void OnDragCompleted(object sender, ManipulationCompletedRoutedEventArgs args)
    {
        if (!_dragging)
        {
            return;
        }

        _dragging = false;

        // Velocities are px/ms, downward positive, which is the same sense as
        // the offset.
        var velocity = args.Velocities.Linear.Y;
        var nearest = NearestIndex(_offset);

        if (Math.Abs(velocity) > Flick)
        {
            var step = velocity > 0 ? -1 : 1;
            var target = nearest + step;

            // Flicked down off the lowest stop: that is a dismissal.
            if (target < 0)
            {
                if (IsDismissible)
                {
                    RequestClose(thrown: true);
                    return;
                }

                target = 0;
            }

            SettleAt(ClampIndex(target), thrown: true);
            return;
        }

        // Released slowly, well below the lowest stop: let it go.
        if (IsDismissible && _offset > _rests[0] + ((_closedOffset - _rests[0]) * CloseFraction))
        {
            RequestClose(thrown: false);
            return;
        }

        SettleAt(nearest, thrown: false);
    }

    private int NearestIndex(double offset)
    {
        var best = 0;
        var bestDistance = double.MaxValue;

        for (var i = 0; i < _rests.Length; i++)
        {
            var distance = Math.Abs(_rests[i] - offset);

            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }

        return best;
    }

    private void SettleAt(int index, bool thrown)
    {
        if (_rests.Length == 0)
        {
            return;
        }

        index = ClampIndex(index);

        if (ActiveSnapIndex != index)
        {
            ActiveSnapIndex = index;
            ActiveSnapIndexChanged?.Invoke(this, index);
        }

        SpringTo(
            _rests[index],
            thrown ? Springs.SheetThrownDamping : Springs.SheetSettleDamping,
            null);
    }

    private void SpringTo(double offset, float damping, Action? completed)
    {
        if (_card is null)
        {
            completed?.Invoke();
            return;
        }

        _offset = offset;
        UpdateScrim();

        var visual = ElementCompositionPreview.GetElementVisual(_card);

        if (!SystemPreferences.AnimationsEnabled)
        {
            visual.Properties.InsertVector3("Translation", new Vector3(0f, (float)offset, 0f));
            completed?.Invoke();
            return;
        }

        var batch = completed is null
            ? null
            : visual.Compositor.CreateScopedBatch(CompositionBatchTypes.Animation);

        visual.StartAnimation(
            "Translation",
            Springs.Vector3(
                visual.Compositor,
                new Vector3(0f, (float)offset, 0f),
                damping,
                Springs.SheetPeriod));

        if (batch is null)
        {
            return;
        }

        batch.Completed += (_, _) => completed!();
        batch.End();
    }

    private void SetOffset(double offset, bool animate = true)
    {
        if (_card is null)
        {
            return;
        }

        _offset = offset;

        if (animate)
        {
            SpringTo(offset, Springs.SheetSettleDamping, null);
            return;
        }

        var visual = ElementCompositionPreview.GetElementVisual(_card);
        visual.StopAnimation("Translation");
        visual.Properties.InsertVector3("Translation", new Vector3(0f, (float)offset, 0f));
        UpdateScrim();
    }

    /// <summary>
    /// The page dims as the sheet rises. Which stop it starts dimming from is
    /// <see cref="FadeFromIndex"/>; below that the scrim stays clear, so a
    /// short sheet can sit over a page that is still fully readable.
    /// </summary>
    private void UpdateScrim()
    {
        if (_scrim is null || _rests.Length == 0)
        {
            return;
        }

        var from = FadeFromIndex < 0 ? _rests.Length - 1 : ClampIndex(FadeFromIndex);
        var start = _rests.Length == 1 ? _closedOffset : _rests[from];
        var end = _rests[^1];

        double progress;

        if (start <= end)
        {
            progress = _offset <= end ? 1d : 0d;
        }
        else
        {
            progress = Math.Clamp((start - _offset) / (start - end), 0d, 1d);
        }

        _scrim.Opacity = progress;
    }

    private void RequestClose(bool thrown = false)
    {
        var args = new DialogClosingEventArgs();
        Closing?.Invoke(this, args);

        if (args.Cancel)
        {
            SettleAt(NearestIndex(_offset), thrown);
            return;
        }

        IsOpen = false;
    }

    /// <summary>Closes the sheet without asking the <see cref="Closing"/> handler.</summary>
    public void Close()
    {
        IsOpen = false;
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SheetAutomationPeer(this);
    }

    private sealed partial class SheetAutomationPeer : FrameworkElementAutomationPeer
    {
        private readonly Sheet _owner;

        internal SheetAutomationPeer(Sheet owner)
            : base(owner)
        {
            _owner = owner;
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Window;
        }

        protected override string GetNameCore()
        {
            var name = base.GetNameCore();
            return string.IsNullOrEmpty(name) ? _owner.Title as string ?? string.Empty : name;
        }
    }
}
