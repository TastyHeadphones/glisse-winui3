using System.Runtime.InteropServices;
using Glisse.Controls;
using Glisse.Demo.Pages;
using Glisse.Demo.Shell;
using Microsoft.UI;
using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.Graphics;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace Glisse.Demo;

/// <summary>
/// The gallery's one window: navigation down the side, a bar across the top,
/// and the page in between. Laid out the way the WinUI Gallery is, and built
/// out of the library it is showing.
/// </summary>
public sealed partial class MainWindow : Window, IShell
{
    private const string Icons = "Segoe Fluent Icons, Segoe MDL2 Assets";

    private readonly Stack<string> _history = new();
    private readonly LaunchOptions _options;
    private readonly AccessibilitySettings _accessibility = new();

    private string _current = string.Empty;
    private RectInt32[] _regions = [];

    internal MainWindow(LaunchOptions options)
    {
        _options = options;

        InitializeComponent();

        Title = "Glisse Gallery";

        // The page runs to the top edge of the window and the caption buttons
        // are drawn over it. The tall option gives a 48 px bar, which is what
        // a row of 32 px controls needs around it.
        ExtendsContentIntoTitleBar = true;
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;

        Resize(options.Width, options.Height);

        BuildNavigation();
        BuildSearch();

        Root.RequestedTheme = AppSettings.Theme;
        AppSettings.ThemeChanged += (_, _) => Root.RequestedTheme = AppSettings.Theme;

        Root.ActualThemeChanged += (_, _) => ApplyTheme();
        Root.Loaded += OnLoaded;
        Root.PointerPressed += OnPointerPressed;

        Provider.SidebarStateChanged += (_, _) => UpdateBrand();

        // The controls in the bar move when the sidebar opens, when the window
        // is resized and when the search field grows, so the regions that let
        // presses through to them are re-read after every layout pass. The
        // read is four rectangles and is skipped when none has moved.
        TopBar.LayoutUpdated += (_, _) => UpdateTitleBarRegions();

        var back = new KeyboardAccelerator { Key = Windows.System.VirtualKey.Left, Modifiers = Windows.System.VirtualKeyModifiers.Menu };
        back.Invoked += (_, args) =>
        {
            args.Handled = true;
            GoBack();
        };
        Root.KeyboardAccelerators.Add(back);

        Navigate(options.Page, push: false);
    }

    // ------------------------------------------------------------- IShell

    public SidebarProvider Layout => Provider;

    public Sidebar Navigation => Nav;

    public void Navigate(string id) => Navigate(id, push: true);

    // --------------------------------------------------------- navigation

    private void BuildNavigation()
    {
        var top = new SidebarMenu();
        top.Items.Add(Row(Catalog.Home, "Home", ""));
        NavGroups.Children.Add(top);

        foreach (var category in Catalog.ByCategory)
        {
            var menu = new SidebarMenu();

            foreach (var info in category)
            {
                menu.Items.Add(Row(info.Id, info.Title, info.Glyph));
            }

            NavGroups.Children.Add(new SidebarGroup
            {
                Label = category.Key,
                Content = menu,
            });
        }

        NavFooter.Items.Add(Row(Catalog.Settings, "Settings", ""));
    }

    private static SidebarMenuItem Row(string id, string title, string glyph)
    {
        var button = new SidebarMenuButton
        {
            Content = title,
            Value = id,
            Tooltip = title,
            Icon = new FontIcon
            {
                FontFamily = new FontFamily(Icons),
                FontSize = 15,
                Glyph = glyph,
            },
        };

        AutomationProperties.SetName(button, title);
        AutomationProperties.SetAutomationId(button, $"Nav_{id}");

        return new SidebarMenuItem { Content = button };
    }

    private void BuildSearch()
    {
        foreach (var info in Catalog.All)
        {
            Search.Items.Add(new GlisseItem(info.Id, info.Title));
        }

        Search.Items.Add(new GlisseItem(Catalog.Settings, "Settings"));

        // A control is found by its name, and also by what it is for: "toggle"
        // should find Switch, and "dropdown" should find Select.
        Search.Filter = (item, text) =>
        {
            if (item.Value == Catalog.Settings)
            {
                return "Settings".Contains(text, StringComparison.CurrentCultureIgnoreCase);
            }

            var info = Catalog.Find(item.Value);

            return info is not null
                && (info.Title.Contains(text, StringComparison.CurrentCultureIgnoreCase)
                    || info.Category.Contains(text, StringComparison.CurrentCultureIgnoreCase)
                    || info.Summary.Contains(text, StringComparison.CurrentCultureIgnoreCase));
        };

        Search.ValueChanged += (_, value) =>
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            Navigate(value, push: true);

            // Emptied on the next turn: the field is still in the middle of
            // committing the choice that brought us here.
            DispatcherQueue.TryEnqueue(() => Search.InputText = string.Empty);
        };
    }

    private void OnNavSelection(object? sender, string value)
    {
        Navigate(value, push: true);
    }

    private void Navigate(string id, bool push)
    {
        var info = Catalog.Find(id);

        if (info is null && id != Catalog.Settings)
        {
            id = Catalog.Home;
        }

        id = info?.Id ?? id;

        if (id == _current)
        {
            return;
        }

        if (push && _current.Length > 0)
        {
            _history.Push(_current);
        }

        _current = id;

        PageHeader.Visibility = info is null ? Visibility.Collapsed : Visibility.Visible;

        if (info is not null)
        {
            PageCategory.Text = info.Category.ToUpperInvariant();
            PageTitle.Text = info.Title;
            PageSummary.Text = info.Summary;
            PageApi.Text = info.Api;
        }

        PageHost.Content = id switch
        {
            Catalog.Home => new HomePage(this),
            Catalog.Settings => new SettingsPage(),
            _ => info!.Create(this),
        };

        Nav.SelectedValue = id;
        Back.IsEnabled = _history.Count > 0;
        PageScroll.ChangeView(null, 0, null, disableAnimation: true);

        Title = info is null ? "Glisse Gallery" : $"{info.Title} - Glisse Gallery";
    }

    private void GoBack()
    {
        if (_history.Count > 0)
        {
            Navigate(_history.Pop(), push: false);
        }
    }

    private void OnBack(object sender, RoutedEventArgs args)
    {
        GoBack();
    }

    /// <summary>The mouse's own back button, where it has one.</summary>
    private void OnPointerPressed(object sender, PointerRoutedEventArgs args)
    {
        if (args.GetCurrentPoint(Root).Properties.IsXButton1Pressed)
        {
            args.Handled = true;
            GoBack();
        }
    }

    private async void OnOpenSource(object sender, RoutedEventArgs args)
    {
        if (Catalog.Find(_current) is { } info)
        {
            await Windows.System.Launcher.LaunchUriAsync(
                new Uri($"{Catalog.Repository}/blob/main/src/Glisse/{info.Source}"));
        }
    }

    private async void OnOpenOriginal(object sender, RoutedEventArgs args)
    {
        await Windows.System.Launcher.LaunchUriAsync(new Uri(Catalog.Original));
    }

    // -------------------------------------------------------------- theme

    private void OnToggleTheme(object sender, RoutedEventArgs args)
    {
        AppSettings.Theme = Root.ActualTheme == ElementTheme.Dark ? ElementTheme.Light : ElementTheme.Dark;
    }

    /// <summary>
    /// Everything the theme reaches that a theme resource cannot: the caption
    /// buttons, which belong to the system, and the washes on the ground,
    /// whose brush does not follow a change to a stop's colour by itself.
    /// </summary>
    private void ApplyTheme()
    {
        var dark = Root.ActualTheme == ElementTheme.Dark;

        ThemeGlyph.Glyph = dark ? "" : "";

        var bar = AppWindow.TitleBar;
        var ink = dark ? Colors.White : Colors.Black;

        bar.ButtonBackgroundColor = Colors.Transparent;
        bar.ButtonInactiveBackgroundColor = Colors.Transparent;
        bar.ButtonForegroundColor = ink;
        bar.ButtonHoverForegroundColor = ink;
        bar.ButtonPressedForegroundColor = ink;
        bar.ButtonInactiveForegroundColor = Color.FromArgb(0x80, ink.R, ink.G, ink.B);
        bar.ButtonHoverBackgroundColor = Color.FromArgb(0x1F, ink.R, ink.G, ink.B);
        bar.ButtonPressedBackgroundColor = Color.FromArgb(0x33, ink.R, ink.G, ink.B);

        // High contrast asks for flat ground, and gets it.
        var washes = !_accessibility.HighContrast;

        WashA.Fill = washes ? Wash("DemoAmbientAColor", dark) : null;
        WashB.Fill = washes ? Wash("DemoAmbientBColor", dark) : null;
        WashC.Fill = washes ? Wash("DemoAmbientCColor", dark) : null;
    }

    /// <summary>A colour that fades to nothing from the middle outwards.</summary>
    private static Brush? Wash(string key, bool dark)
    {
        if (!Application.Current.Resources.ThemeDictionaries.TryGetValue(dark ? "Dark" : "Light", out var found)
            || found is not ResourceDictionary theme
            || !theme.TryGetValue(key, out var value)
            || value is not Color colour)
        {
            return null;
        }

        var brush = new RadialGradientBrush();
        brush.GradientStops.Add(new GradientStop { Offset = 0, Color = colour });
        brush.GradientStops.Add(new GradientStop { Offset = 1, Color = Color.FromArgb(0, colour.R, colour.G, colour.B) });
        return brush;
    }

    // ------------------------------------------------------------- window

    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        ApplyTheme();
        UpdateBrand();
        UpdateTitleBarRegions();

        // What a screenshot run asks for: a page already scrolled to the part
        // in question, with its source showing.
        if (_options.Scroll <= 0 && !_options.ShowSource)
        {
            return;
        }

        var settle = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };

        settle.Tick += (_, _) =>
        {
            settle.Stop();

            if (_options.ShowSource)
            {
                foreach (var example in Descendants<ControlExample>(PageHost))
                {
                    example.ShowSource();
                }
            }

            if (_options.Scroll > 0)
            {
                PageScroll.UpdateLayout();
                PageScroll.ChangeView(null, _options.Scroll, null, disableAnimation: true);
            }
        };

        settle.Start();
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject root)
        where T : DependencyObject
    {
        var count = VisualTreeHelper.GetChildrenCount(root);

        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);

            if (child is T match)
            {
                yield return match;
            }

            foreach (var deeper in Descendants<T>(child))
            {
                yield return deeper;
            }
        }
    }

    /// <summary>On a rail there is room for the mark and nothing else.</summary>
    private void UpdateBrand()
    {
        Brand.Visibility = Nav.IsExpanded ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>
    /// The top 48 px of the window is title bar: a press there drags the
    /// window. The controls that sit in it have to be marked out one by one,
    /// in physical pixels, for presses on them to arrive.
    /// </summary>
    private void UpdateTitleBarRegions()
    {
        if (Root.XamlRoot is not { } xamlRoot)
        {
            return;
        }

        var scale = xamlRoot.RasterizationScale;

        // The caption buttons' own width, so the bar stops short of them.
        var inset = AppWindow.TitleBar.RightInset / scale;

        if (inset > 0 && Math.Abs(CaptionColumn.Width.Value - inset) > 0.5)
        {
            CaptionColumn.Width = new GridLength(inset);
        }

        var regions = new List<RectInt32>();

        foreach (var control in new FrameworkElement[] { Trigger, Back, Search, ThemeButton })
        {
            if (control.Visibility != Visibility.Visible || control.ActualWidth <= 0)
            {
                continue;
            }

            var bounds = control
                .TransformToVisual(null)
                .TransformBounds(new Rect(0, 0, control.ActualWidth, control.ActualHeight));

            regions.Add(new RectInt32(
                (int)Math.Round(bounds.X * scale),
                (int)Math.Round(bounds.Y * scale),
                (int)Math.Round(bounds.Width * scale),
                (int)Math.Round(bounds.Height * scale)));
        }

        if (regions.SequenceEqual(_regions))
        {
            return;
        }

        _regions = [.. regions];

        InputNonClientPointerSource
            .GetForWindowId(AppWindow.Id)
            .SetRegionRects(NonClientRegionKind.Passthrough, _regions);
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr window);

    /// <summary>Sizes the window in the units the layout is written in.</summary>
    private void Resize(int width, int height)
    {
        // AppWindow.Resize takes physical pixels, and the XAML root that knows
        // the scale does not exist yet, so the window is asked directly.
        var handle = Win32Interop.GetWindowFromWindowId(AppWindow.Id);
        var scale = GetDpiForWindow(handle) / 96d;

        AppWindow.Resize(new SizeInt32((int)(width * scale), (int)(height * scale)));
    }
}
