using System.Collections.ObjectModel;
using System.Windows.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;

namespace Glisse.Controls;

/// <summary>One button in a <see cref="ToolbarGroup"/>.</summary>
public partial class ToolbarItem : DependencyObject
{
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label),
        typeof(string),
        typeof(ToolbarItem),
        new PropertyMetadata(string.Empty));

    /// <summary>
    /// With an icon, this is the button's accessible name and its tooltip
    /// rather than visible text.
    /// </summary>
    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(object),
        typeof(ToolbarItem),
        new PropertyMetadata(null));

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.Register(
        nameof(IsEnabled),
        typeof(bool),
        typeof(ToolbarItem),
        new PropertyMetadata(true));

    public bool IsEnabled
    {
        get => (bool)GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, value);
    }

    public static readonly DependencyProperty IsPressedProperty = DependencyProperty.Register(
        nameof(IsPressed),
        typeof(bool),
        typeof(ToolbarItem),
        new PropertyMetadata(false));

    /// <summary>A button that stays down, such as Bold in an editor.</summary>
    public bool IsPressed
    {
        get => (bool)GetValue(IsPressedProperty);
        set => SetValue(IsPressedProperty, value);
    }

    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
        nameof(Command),
        typeof(ICommand),
        typeof(ToolbarItem),
        new PropertyMetadata(null));

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(
        nameof(CommandParameter),
        typeof(object),
        typeof(ToolbarItem),
        new PropertyMetadata(null));

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <summary>Raised when the button is pressed.</summary>
    public event EventHandler? Selected;

    internal void RaiseSelected()
    {
        Selected?.Invoke(this, EventArgs.Empty);

        if (Command?.CanExecute(CommandParameter) == true)
        {
            Command.Execute(CommandParameter);
        }
    }
}

/// <summary>
/// A group of buttons gathered onto one piece of glass. The web library writes
/// this as a nested array inside <c>items</c>.
/// </summary>
[ContentProperty(Name = nameof(Items))]
public partial class ToolbarGroup : DependencyObject
{
    public ToolbarGroup()
    {
        Items = new ObservableCollection<ToolbarItem>();
    }

    public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(
        nameof(Items),
        typeof(ObservableCollection<ToolbarItem>),
        typeof(ToolbarGroup),
        new PropertyMetadata(null));

    public ObservableCollection<ToolbarItem> Items
    {
        get => (ObservableCollection<ToolbarItem>)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }
}

/// <summary>
/// Pushes everything after it to the far end of the bar. The web library writes
/// this as the string <c>"spacer"</c>.
/// </summary>
public partial class ToolbarSpacer : DependencyObject
{
}

/// <summary>
/// The window's title in the bar, with an optional subtitle under it.
/// </summary>
public partial class ToolbarTitle : Control
{
    public ToolbarTitle()
    {
        DefaultStyleKey = typeof(ToolbarTitle);
    }

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ToolbarTitle),
        new PropertyMetadata(string.Empty));

    /// <summary>Cut short before the buttons give way.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public static readonly DependencyProperty SubtitleProperty = DependencyProperty.Register(
        nameof(Subtitle),
        typeof(string),
        typeof(ToolbarTitle),
        new PropertyMetadata(string.Empty, OnSubtitleChanged));

    public string Subtitle
    {
        get => (string)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    private static void OnSubtitleChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var title = (ToolbarTitle)sender;
        VisualStateManager.GoToState(
            title,
            string.IsNullOrEmpty(title.Subtitle) ? "NoSubtitle" : "WithSubtitle",
            true);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        VisualStateManager.GoToState(
            this,
            string.IsNullOrEmpty(Subtitle) ? "NoSubtitle" : "WithSubtitle",
            false);
    }
}

/// <summary>A toolbar entry: a group, a spacer, or any element.</summary>
public partial class ToolbarEntryCollection : ObservableCollection<DependencyObject>
{
}

/// <summary>
/// The bar across the top of a window, its buttons gathered into groups of
/// glass.
/// </summary>
/// <remarks>
/// <para>
/// The bar itself is not glass: each group is. That is what makes a toolbar
/// read as a few floating clusters over the content rather than one band across
/// the top, and it is why the groups are generated rather than templated.
/// </para>
/// <para>
/// An entry may also be any element - a <see cref="ToolbarTitle"/>, a
/// <see cref="SearchField"/>, a <see cref="SegmentedControl"/> - and it sits in
/// the bar as it is, at the buttons' height.
/// </para>
/// </remarks>
[ContentProperty(Name = nameof(Items))]
public partial class Toolbar : Control
{
    private const string EntriesPartName = "PART_Entries";

    /// <summary>Buttons in a group are square, at the standard control height.</summary>
    private const double ButtonExtent = 32;

    private Grid? _entries;

    public Toolbar()
    {
        DefaultStyleKey = typeof(Toolbar);
        Items = new ToolbarEntryCollection();
        Items.CollectionChanged += (_, _) => Rebuild();
    }

    public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(
        nameof(Items),
        typeof(ToolbarEntryCollection),
        typeof(Toolbar),
        new PropertyMetadata(null));

    public ToolbarEntryCollection Items
    {
        get => (ToolbarEntryCollection)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _entries = GetTemplateChild(EntriesPartName) as Grid;
        Rebuild();
    }

    private void Rebuild()
    {
        if (_entries is null)
        {
            return;
        }

        var grid = _entries;
        grid.Children.Clear();
        grid.ColumnDefinitions.Clear();

        var column = 0;

        foreach (var entry in Items)
        {
            switch (entry)
            {
                case ToolbarSpacer:
                    // A star column eats the slack, which pushes everything
                    // after it to the far end.
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    column++;
                    continue;

                case ToolbarGroup group:
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    var built = BuildGroup(group);
                    Grid.SetColumn(built, column);
                    grid.Children.Add(built);
                    column++;
                    continue;

                case FrameworkElement element:
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    element.VerticalAlignment = VerticalAlignment.Center;
                    element.Margin = new Thickness(4, 0, 4, 0);
                    Grid.SetColumn(element, column);
                    grid.Children.Add(element);
                    column++;
                    continue;
            }
        }
    }

    /// <summary>
    /// One piece of glass holding the group's buttons, with the group's own
    /// press physics so the whole cluster flexes together.
    /// </summary>
    private FrameworkElement BuildGroup(ToolbarGroup group)
    {
        var glass = new Glass
        {
            Variant = GlassVariant.Control,
            CornerRadius = new CornerRadius(ButtonExtent / 2d),
            Height = ButtonExtent,
            Margin = new Thickness(4, 0, 4, 0),
            VerticalAlignment = VerticalAlignment.Center,
            IsInteractive = true,
        };

        var row = new StackPanel { Orientation = Orientation.Horizontal };

        foreach (var item in group.Items)
        {
            var button = new ToolbarButton
            {
                Item = item,
                Icon = item.Icon,
                Content = item.Icon is null ? item.Label : null,
                IsEnabled = item.IsEnabled,
                IsChecked = item.IsPressed,
                Width = item.Icon is null ? double.NaN : ButtonExtent,
                Height = ButtonExtent,
            };

            if (!string.IsNullOrEmpty(item.Label))
            {
                AutomationProperties.SetName(button, item.Label);
                ToolTipService.SetToolTip(button, item.Label);
            }

            button.Click += (_, _) => item.RaiseSelected();
            row.Children.Add(button);
        }

        glass.Content = row;
        return glass;
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ToolbarAutomationPeer(this);
    }

    private sealed partial class ToolbarAutomationPeer : FrameworkElementAutomationPeer
    {
        internal ToolbarAutomationPeer(Toolbar owner)
            : base(owner)
        {
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.ToolBar;
        }
    }
}

/// <summary>One button inside a toolbar group. Internal chrome.</summary>
public partial class ToolbarButton : Microsoft.UI.Xaml.Controls.Primitives.ButtonBase
{
    public ToolbarButton()
    {
        DefaultStyleKey = typeof(ToolbarButton);
    }

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(object),
        typeof(ToolbarButton),
        new PropertyMetadata(null, OnVisualChanged));

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(
        nameof(IsChecked),
        typeof(bool),
        typeof(ToolbarButton),
        new PropertyMetadata(false, OnVisualChanged));

    /// <summary>A button that stays down.</summary>
    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    internal ToolbarItem? Item { get; set; }

    private static void OnVisualChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((ToolbarButton)sender).UpdateStates();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateStates();
    }

    private void UpdateStates()
    {
        VisualStateManager.GoToState(this, IsChecked ? "Checked" : "Unchecked", true);
        VisualStateManager.GoToState(this, Icon is null ? "NoIcon" : "WithIcon", true);
    }
}
