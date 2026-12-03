using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace Glisse.Controls;

/// <summary>
/// A text field on glass.
/// </summary>
public partial class Input : Control
{
    private const string TextBoxPartName = "PART_TextBox";
    private const string ClearButtonPartName = "PART_ClearButton";
    private const string IconPresenterPartName = "PART_IconPresenter";
    private const string LayoutRootPartName = "LayoutRoot";

    // The inner TextBox's own brush keys, and the token each is painted from.
    private static readonly (string Key, string Token)[] TextBrushes =
    [
        ("TextControlForeground", "GlisseForegroundBrush"),
        ("TextControlForegroundPointerOver", "GlisseForegroundBrush"),
        ("TextControlForegroundFocused", "GlisseForegroundBrush"),
        ("TextControlForegroundDisabled", "GlisseDisabledForegroundBrush"),
        ("TextControlPlaceholderForeground", "GlissePlaceholderBrush"),
        ("TextControlPlaceholderForegroundPointerOver", "GlissePlaceholderBrush"),
        ("TextControlPlaceholderForegroundFocused", "GlissePlaceholderBrush"),
        ("TextControlPlaceholderForegroundDisabled", "GlisseDisabledForegroundBrush"),
        ("TextControlSelectionHighlightColor", "GlisseFillBrush"),
    ];

    private TextBox? _textBox;
    private Microsoft.UI.Xaml.Controls.Primitives.ButtonBase? _clearButton;
    private bool _suppressTextSync;

    public Input()
    {
        DefaultStyleKey = typeof(Input);
        Loaded += (_, _) =>
        {
            ApplyMetrics();
            ApplyTextBrushes();
        };
        ActualThemeChanged += (_, _) => ApplyTextBrushes();
    }

    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(
        nameof(Text),
        typeof(string),
        typeof(Input),
        new PropertyMetadata(string.Empty, OnTextChanged));

    /// <summary>What the field holds.</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value ?? string.Empty);
    }

    public static readonly DependencyProperty PlaceholderTextProperty = DependencyProperty.Register(
        nameof(PlaceholderText),
        typeof(string),
        typeof(Input),
        new PropertyMetadata(string.Empty));

    public string PlaceholderText
    {
        get => (string)GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
        nameof(Icon),
        typeof(object),
        typeof(Input),
        new PropertyMetadata(null, OnChromeChanged));

    /// <summary>Shown before the text.</summary>
    public object? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public static readonly DependencyProperty TrailingProperty = DependencyProperty.Register(
        nameof(Trailing),
        typeof(object),
        typeof(Input),
        new PropertyMetadata(null, OnChromeChanged));

    /// <summary>
    /// After the text: a unit, a keyboard hint, a button.
    /// </summary>
    public object? Trailing
    {
        get => GetValue(TrailingProperty);
        set => SetValue(TrailingProperty, value);
    }

    public static readonly DependencyProperty IsClearableProperty = DependencyProperty.Register(
        nameof(IsClearable),
        typeof(bool),
        typeof(Input),
        new PropertyMetadata(false, OnChromeChanged));

    /// <summary>A button that clears the field once it has text.</summary>
    public bool IsClearable
    {
        get => (bool)GetValue(IsClearableProperty);
        set => SetValue(IsClearableProperty, value);
    }

    public static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
        nameof(Size),
        typeof(GlisseSize),
        typeof(Input),
        new PropertyMetadata(GlisseSize.Inherit, OnSizeChanged));

    /// <summary>28 / 32 / 40 px, or the enclosing <see cref="Modal"/>'s size.</summary>
    public GlisseSize Size
    {
        get => (GlisseSize)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>Raised after <see cref="Text"/> changes.</summary>
    public event EventHandler<string>? TextChanged;

    private static void OnTextChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var input = (Input)sender;

        if (input._textBox is not null && !input._suppressTextSync)
        {
            input._textBox.Text = input.Text;
        }

        input.UpdateChrome();
        input.TextChanged?.Invoke(input, input.Text);
    }

    private static void OnChromeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((Input)sender).UpdateChrome();
    }

    private static void OnSizeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        ((Input)sender).ApplyMetrics();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_textBox is not null)
        {
            _textBox.TextChanged -= OnTextBoxTextChanged;
            _textBox.GotFocus -= OnTextBoxFocusChanged;
            _textBox.LostFocus -= OnTextBoxFocusChanged;
            _textBox.Loaded -= OnTextBoxLoaded;
        }

        if (_clearButton is not null)
        {
            _clearButton.Click -= OnClearClick;
        }

        _textBox = GetTemplateChild(TextBoxPartName) as TextBox;
        _clearButton = GetTemplateChild(ClearButtonPartName) as Microsoft.UI.Xaml.Controls.Primitives.ButtonBase;

        if (_textBox is not null)
        {
            _textBox.Text = Text;
            _textBox.TextChanged += OnTextBoxTextChanged;
            _textBox.GotFocus += OnTextBoxFocusChanged;
            _textBox.LostFocus += OnTextBoxFocusChanged;
            _textBox.Loaded += OnTextBoxLoaded;
            RetireBuiltInClearButton();
        }

        if (_clearButton is not null)
        {
            _clearButton.Click += OnClearClick;
        }

        ApplyMetrics();
        ApplyTextBrushes();
        UpdateChrome();
    }

    /// <summary>
    /// Paints the text box's brushes from the tokens of the theme the field is
    /// shown in.
    /// </summary>
    /// <remarks>
    /// The text box looks its colours up by key, and the template answers
    /// those keys with brushes of this field's own. Changing a brush's colour
    /// reaches every place the text box already holds it, which replacing the
    /// brush would not.
    /// </remarks>
    private void ApplyTextBrushes()
    {
        if (GetTemplateChild(LayoutRootPartName) is not FrameworkElement root)
        {
            return;
        }

        foreach (var (key, token) in TextBrushes)
        {
            if (root.Resources.TryGetValue(key, out var held)
                && held is SolidColorBrush target
                && ThemeTokens.Brush(this, token) is SolidColorBrush source)
            {
                target.Color = source.Color;
                target.Opacity = source.Opacity;
            }
        }
    }

    private void OnTextBoxLoaded(object sender, RoutedEventArgs args)
    {
        RetireBuiltInClearButton();
    }

    /// <summary>
    /// Takes away the clear button the text box brings with it.
    /// </summary>
    /// <remarks>
    /// The platform's text box shows a button of its own while it is focused
    /// and holds text, and offers no property to say otherwise. The field has
    /// its own clear button, in its own place and style, so the built-in one
    /// is given no room and no way to be pressed. Its visibility is left
    /// alone: the text box's own states go on setting that.
    /// </remarks>
    private void RetireBuiltInClearButton()
    {
        if (_textBox is null)
        {
            return;
        }

        var builtIn = VisualTreeWalk
            .Descendants(_textBox)
            .OfType<Microsoft.UI.Xaml.Controls.Button>()
            .FirstOrDefault(button => button.Name == "DeleteButton");

        if (builtIn is not null)
        {
            builtIn.Width = 0;
            builtIn.MinWidth = 0;
            builtIn.Opacity = 0;
            builtIn.IsHitTestVisible = false;
        }
    }

    /// <summary>Puts the caret after the last character.</summary>
    internal void CaretToEnd()
    {
        if (_textBox is not null)
        {
            _textBox.SelectionStart = _textBox.Text.Length;
            _textBox.SelectionLength = 0;
        }
    }

    private void ApplyMetrics()
    {
        var metrics = SizeMetrics.Resolve(this, Size);
        Height = metrics.Height;
        MinHeight = metrics.Height;
        CornerRadius = metrics.CornerRadius;
        FontSize = metrics.FontSize;
        Padding = new Thickness(metrics.Padding.Left, 0, metrics.Padding.Right, 0);

        if (GetTemplateChild(IconPresenterPartName) is FrameworkElement icon)
        {
            icon.Width = metrics.IconSize;
            icon.Height = metrics.IconSize;
            icon.Margin = new Thickness(0, 0, metrics.Gap, 0);
        }
    }

    private void OnTextBoxTextChanged(object sender, TextChangedEventArgs args)
    {
        if (_textBox is null)
        {
            return;
        }

        // Guard the round trip: writing Text back into the TextBox from the
        // property changed handler would move the caret to the end on
        // every keystroke.
        _suppressTextSync = true;
        Text = _textBox.Text;
        _suppressTextSync = false;
    }

    private void OnTextBoxFocusChanged(object sender, RoutedEventArgs args)
    {
        UpdateChrome();
    }

    private void OnClearClick(object sender, RoutedEventArgs args)
    {
        Text = string.Empty;
        _textBox?.Focus(FocusState.Programmatic);
    }

    /// <summary>
    /// Decides which of the two trailing slots shows. The clear button replaces
    /// whatever <see cref="Trailing"/> holds while there is text, which is how
    /// a SearchField's keyboard hint gives way as you type.
    /// </summary>
    private void UpdateChrome()
    {
        var hasText = !string.IsNullOrEmpty(Text);
        var showClear = IsClearable && hasText;

        VisualStateManager.GoToState(this, showClear ? "ClearVisible" : "ClearHidden", true);
        VisualStateManager.GoToState(
            this,
            Trailing is not null && !showClear ? "TrailingVisible" : "TrailingHidden",
            true);

        VisualStateManager.GoToState(this, Icon is null ? "NoIcon" : "WithIcon", true);
    }

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);

        // The control is the tab stop; the TextBox inside it takes the caret.
        if (_textBox is not null && FocusState != FocusState.Unfocused)
        {
            _textBox.Focus(FocusState);
        }
    }

    protected override void OnTapped(TappedRoutedEventArgs e)
    {
        base.OnTapped(e);
        _textBox?.Focus(FocusState.Pointer);
    }
}

/// <summary>
/// An <see cref="Input"/> for searching: a magnifier, a placeholder and a clear
/// button. Takes every Input property.
/// </summary>
/// <remarks>
/// The clear button is on unless <see cref="Input.IsClearable"/> is set false,
/// which is the one difference from Input's own default.
/// </remarks>
public partial class SearchField : Input
{
    public SearchField()
    {
        DefaultStyleKey = typeof(SearchField);

        IsClearable = true;

        if (string.IsNullOrEmpty(PlaceholderText))
        {
            PlaceholderText = "Search";
        }

        if (Icon is null)
        {
            Icon = new FontIcon
            {
                // Segoe Fluent Icons: Search.
                Glyph = "",
                FontSize = 14,
            };
        }
    }
}
