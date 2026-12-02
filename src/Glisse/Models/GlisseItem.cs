using System.Collections.ObjectModel;
using System.Windows.Input;
using Microsoft.UI.Xaml;

namespace Glisse.Controls;

/// <summary>
/// One option in a control that offers a few of them: a segment, a radio
/// button, a row in a Select or Combobox, a tab.
/// </summary>
/// <remarks>
/// The web library gives each of those controls its own item shape
/// (<c>{ value, label }</c>, <c>{ value, label, disabled }</c>,
/// <c>{ value, label, icon, href }</c>). They are the same thing with different
/// fields filled in, so this is one type: a control simply ignores what it has
/// no use for. It derives from <see cref="DependencyObject"/> so a label or an
/// icon can be bound.
/// </remarks>
public partial class GlisseItem : DependencyObject
{
    public GlisseItem()
    {
    }

    public GlisseItem(string value, object? label = null)
    {
        Value = value;
        Label = label ?? value;
    }

    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(string),
        typeof(GlisseItem),
        new PropertyMetadata(string.Empty));

    /// <summary>What the control reports as its value when this item is chosen.</summary>
    public string Value
    {
        get => (string)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label),
        typeof(object),
        typeof(GlisseItem),
        new PropertyMetadata(null));

    /// <summary>
    /// What the item reads as. A string, or any element. Left null, the
    /// <see cref="Value"/> is shown - which is what the web library's Combobox
    /// does when an item has no <c>label</c>.
    /// </summary>
    public object? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(object),
        typeof(GlisseItem),
        new PropertyMetadata(null));

    /// <summary>
    /// Shown before the label. Any element; a <see cref="Microsoft.UI.Xaml.Controls.FontIcon"/>
    /// is the usual choice. Used by TabBar and Combobox.
    /// </summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.Register(
        nameof(IsEnabled),
        typeof(bool),
        typeof(GlisseItem),
        new PropertyMetadata(true));

    public bool IsEnabled
    {
        get => (bool)GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, value);
    }

    /// <summary>The text an item reads as, for filtering and for a closed Select.</summary>
    internal string DisplayText => Label switch
    {
        null => Value,
        string text => text,
        _ => Label.ToString() ?? Value,
    };
}

/// <summary>A collection of <see cref="GlisseItem"/>, so XAML can fill it in place.</summary>
public partial class GlisseItemCollection : ObservableCollection<GlisseItem>
{
}

/// <summary>
/// One action in a <see cref="Menu"/> or <see cref="ContextMenu"/>.
/// </summary>
public partial class GlisseMenuItem : DependencyObject
{
    public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
        nameof(Label),
        typeof(object),
        typeof(GlisseMenuItem),
        new PropertyMetadata(null));

    public object? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(object),
        typeof(GlisseMenuItem),
        new PropertyMetadata(null));

    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public static readonly DependencyProperty IsDestructiveProperty = DependencyProperty.Register(
        nameof(IsDestructive),
        typeof(bool),
        typeof(GlisseMenuItem),
        new PropertyMetadata(false));

    /// <summary>An action that deletes, or that cannot be undone.</summary>
    public bool IsDestructive
    {
        get => (bool)GetValue(IsDestructiveProperty);
        set => SetValue(IsDestructiveProperty, value);
    }

    public static readonly DependencyProperty IsEnabledProperty = DependencyProperty.Register(
        nameof(IsEnabled),
        typeof(bool),
        typeof(GlisseMenuItem),
        new PropertyMetadata(true));

    public bool IsEnabled
    {
        get => (bool)GetValue(IsEnabledProperty);
        set => SetValue(IsEnabledProperty, value);
    }

    public static readonly DependencyProperty CommandProperty = DependencyProperty.Register(
        nameof(Command),
        typeof(ICommand),
        typeof(GlisseMenuItem),
        new PropertyMetadata(null));

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public static readonly DependencyProperty CommandParameterProperty = DependencyProperty.Register(
        nameof(CommandParameter),
        typeof(object),
        typeof(GlisseMenuItem),
        new PropertyMetadata(null));

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <summary>Raised when the item is chosen. The web library's <c>onSelect</c>.</summary>
    public event EventHandler? Selected;

    internal void RaiseSelected()
    {
        Selected?.Invoke(this, EventArgs.Empty);

        if (Command?.CanExecute(CommandParameter) == true)
        {
            Command.Execute(CommandParameter);
        }
    }

    internal string DisplayText => Label as string ?? Label?.ToString() ?? string.Empty;
}

/// <summary>
/// A rule between groups of menu items. The web library writes this as the
/// string <c>"separator"</c> in the items array; in XAML it is its own element.
/// </summary>
public partial class GlisseMenuSeparator : GlisseMenuItem
{
}

/// <summary>A collection of menu items, so XAML can fill it in place.</summary>
public partial class GlisseMenuItemCollection : ObservableCollection<GlisseMenuItem>
{
}
