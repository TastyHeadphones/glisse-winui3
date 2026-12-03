using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;

namespace Glisse.Demo.Shell;

/// <summary>
/// One example on a control's page, laid out the way the WinUI Gallery lays
/// its own out: the live control, the options that change it beside it, and
/// the markup that made it underneath.
/// </summary>
/// <remarks>
/// The markup shown is a string kept beside the live XAML, not the live XAML
/// read back. Reading it back would mean loading markup at run time, which
/// needs the XAML metadata of every type in it to survive trimming; a string
/// costs a little care when an example changes and nothing else.
/// </remarks>
[ContentProperty(Name = nameof(Example))]
public sealed partial class ControlExample : UserControl
{
    /// <summary>Below this width the options drop under the stage.</summary>
    private const double StackBelow = 640d;

    private readonly Dictionary<Scene, Button> _swatches = [];
    private Scene _scene;
    private bool _sceneChosenHere;
    private DispatcherTimer? _copied;

    public ControlExample()
    {
        InitializeComponent();

        BuildSwatches();
        SetScene(AppSettings.Scene);

        LanguagePicker.ValueChanged += (_, _) => RenderCode();
        SizeChanged += (_, _) => PlaceOptions();
        ActualThemeChanged += (_, _) => RenderCode();

        Loaded += (_, _) => AppSettings.SceneChanged += OnDefaultSceneChanged;
        Unloaded += (_, _) => AppSettings.SceneChanged -= OnDefaultSceneChanged;

        UpdateHeading();
    }

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(ControlExample),
        new PropertyMetadata(string.Empty, (sender, _) => ((ControlExample)sender).UpdateHeading()));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        nameof(Description),
        typeof(string),
        typeof(ControlExample),
        new PropertyMetadata(string.Empty, (sender, _) => ((ControlExample)sender).UpdateHeading()));

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public static readonly DependencyProperty ExampleProperty = DependencyProperty.Register(
        nameof(Example),
        typeof(object),
        typeof(ControlExample),
        new PropertyMetadata(null, (sender, args) => ((ControlExample)sender).ExampleHost.Content = args.NewValue));

    /// <summary>The live control, or a panel of them.</summary>
    public object? Example
    {
        get => GetValue(ExampleProperty);
        set => SetValue(ExampleProperty, value);
    }

    public static readonly DependencyProperty OptionsProperty = DependencyProperty.Register(
        nameof(Options),
        typeof(object),
        typeof(ControlExample),
        new PropertyMetadata(null, (sender, args) => ((ControlExample)sender).OnOptionsChanged(args.NewValue)));

    /// <summary>Controls that change the example. Shown beside the stage.</summary>
    public object? Options
    {
        get => GetValue(OptionsProperty);
        set => SetValue(OptionsProperty, value);
    }

    public static readonly DependencyProperty XamlProperty = DependencyProperty.Register(
        nameof(Xaml),
        typeof(string),
        typeof(ControlExample),
        new PropertyMetadata(string.Empty, (sender, _) => ((ControlExample)sender).OnSourceChanged()));

    /// <summary>The markup behind the example.</summary>
    public string Xaml
    {
        get => (string)GetValue(XamlProperty);
        set => SetValue(XamlProperty, value);
    }

    public static readonly DependencyProperty CSharpProperty = DependencyProperty.Register(
        nameof(CSharp),
        typeof(string),
        typeof(ControlExample),
        new PropertyMetadata(string.Empty, (sender, _) => ((ControlExample)sender).OnSourceChanged()));

    /// <summary>The code behind the example, when it needs any.</summary>
    public string CSharp
    {
        get => (string)GetValue(CSharpProperty);
        set => SetValue(CSharpProperty, value);
    }

    public static readonly DependencyProperty StageMinHeightProperty = DependencyProperty.Register(
        nameof(StageMinHeight),
        typeof(double),
        typeof(ControlExample),
        new PropertyMetadata(220d, (sender, args) => ((ControlExample)sender).Stage.MinHeight = (double)args.NewValue));

    public double StageMinHeight
    {
        get => (double)GetValue(StageMinHeightProperty);
        set => SetValue(StageMinHeightProperty, value);
    }

    public static readonly DependencyProperty ExampleAlignmentProperty = DependencyProperty.Register(
        nameof(ExampleAlignment),
        typeof(HorizontalAlignment),
        typeof(ControlExample),
        new PropertyMetadata(
            HorizontalAlignment.Center,
            (sender, args) => ((ControlExample)sender).ExampleHost.HorizontalAlignment = (HorizontalAlignment)args.NewValue));

    /// <summary>Centre by default; Stretch for an example that fills the stage.</summary>
    public HorizontalAlignment ExampleAlignment
    {
        get => (HorizontalAlignment)GetValue(ExampleAlignmentProperty);
        set => SetValue(ExampleAlignmentProperty, value);
    }

    private void UpdateHeading()
    {
        TitleText.Text = Title;
        TitleText.Visibility = string.IsNullOrEmpty(Title) ? Visibility.Collapsed : Visibility.Visible;

        NoteText.Text = Description;
        NoteText.Visibility = string.IsNullOrEmpty(Description) ? Visibility.Collapsed : Visibility.Visible;

        Heading.Visibility = string.IsNullOrEmpty(Title) && string.IsNullOrEmpty(Description)
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private void OnOptionsChanged(object? options)
    {
        OptionsHost.Content = options;
        OptionsPane.Visibility = options is null ? Visibility.Collapsed : Visibility.Visible;
        PlaceOptions();
    }

    /// <summary>Beside the stage when there is room, under it when there is not.</summary>
    private void PlaceOptions()
    {
        var stacked = ActualWidth > 0 && ActualWidth < StackBelow;

        Grid.SetRow(OptionsPane, stacked ? 1 : 0);
        Grid.SetColumn(OptionsPane, stacked ? 0 : 1);
        Grid.SetColumnSpan(OptionsPane, stacked ? 2 : 1);
        Grid.SetColumnSpan(Stage, stacked ? 2 : 1);

        OptionsPane.Width = stacked ? double.NaN : 252d;
    }

    // ----------------------------------------------------------- the scene

    private void BuildSwatches()
    {
        foreach (var scene in Scenes.All)
        {
            var swatch = new Button
            {
                Style = (Style)Application.Current.Resources["DemoSwatchButtonStyle"],
                Background = Scenes.Swatch(scene),
                Tag = scene,
            };

            AutomationProperties.SetName(swatch, $"{Scenes.Name(scene)} backdrop");
            ToolTipService.SetToolTip(swatch, Scenes.Name(scene));

            swatch.Click += (_, _) =>
            {
                _sceneChosenHere = true;
                SetScene(scene);
            };

            _swatches[scene] = swatch;
            Swatches.Children.Add(swatch);
        }
    }

    private void OnDefaultSceneChanged(object? sender, EventArgs args)
    {
        // A stage whose own swatch was pressed keeps what was chosen for it.
        if (!_sceneChosenHere)
        {
            SetScene(AppSettings.Scene);
        }
    }

    private void SetScene(Scene scene)
    {
        _scene = scene;
        Scenery.Scene = scene;
        StageHost.RequestedTheme = Scenes.Theme(scene);

        foreach (var (candidate, swatch) in _swatches)
        {
            var chosen = candidate == scene;
            swatch.BorderThickness = new Thickness(chosen ? 2 : 0);
            swatch.BorderBrush = new SolidColorBrush(
                candidate is Scene.Meadow or Scene.Plain ? Colors.Black : Colors.White);
        }
    }

    // ---------------------------------------------------------- the source

    private void OnSourceChanged()
    {
        var hasXaml = !string.IsNullOrWhiteSpace(Xaml);
        var hasCSharp = !string.IsNullOrWhiteSpace(CSharp);

        SourcePane.Visibility = hasXaml || hasCSharp ? Visibility.Visible : Visibility.Collapsed;
        LanguagePicker.Visibility = hasXaml && hasCSharp ? Visibility.Visible : Visibility.Collapsed;

        if (!hasXaml && hasCSharp)
        {
            LanguagePicker.Value = "csharp";
        }

        RenderCode();
    }

    private string CurrentCode()
    {
        var csharp = LanguagePicker.Value == "csharp" || string.IsNullOrWhiteSpace(Xaml);
        return CodeHighlighter.Tidy(csharp ? CSharp : Xaml);
    }

    private void RenderCode()
    {
        if (SourceBody.Visibility != Visibility.Visible)
        {
            return;
        }

        var csharp = LanguagePicker.Value == "csharp" || string.IsNullOrWhiteSpace(Xaml);

        CodeHighlighter.Render(
            CodeText,
            CurrentCode(),
            csharp ? CodeLanguage.CSharp : CodeLanguage.Xaml,
            ActualTheme == ElementTheme.Dark);
    }

    private void OnToggleSource(object sender, RoutedEventArgs args)
    {
        var open = SourceBody.Visibility != Visibility.Visible;

        SourceBody.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        SourceChevron.Glyph = open ? "" : "";

        RenderCode();
    }

    /// <summary>Opens the source without a press: what a screenshot run asks for.</summary>
    internal void ShowSource()
    {
        if (SourcePane.Visibility == Visibility.Visible && SourceBody.Visibility != Visibility.Visible)
        {
            OnToggleSource(this, new RoutedEventArgs());
        }
    }

    private void OnCopy(object sender, RoutedEventArgs args)
    {
        try
        {
            var package = new DataPackage();
            package.SetText(CurrentCode());
            Clipboard.SetContent(package);
        }
        catch (Exception)
        {
            // The clipboard can be held by another process for a moment;
            // there is nothing to do but let the press go unanswered.
            return;
        }

        // The glyph becomes a tick for a moment: the only sign that a copy,
        // which changes nothing on screen, actually happened.
        CopyGlyph.Glyph = "";

        _copied?.Stop();
        _copied = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1400) };
        _copied.Tick += (_, _) =>
        {
            _copied?.Stop();
            CopyGlyph.Glyph = "";
        };
        _copied.Start();
    }
}
