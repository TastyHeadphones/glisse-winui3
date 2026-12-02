using Glisse.Controls;
using Glisse.Demo.Pages;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo;

public sealed partial class MainWindow : Window
{
    private readonly Dictionary<string, (string Title, Func<UIElement> Build)> _pages;

    public MainWindow()
    {
        InitializeComponent();

        Title = "Glisse for WinUI 3";

        // The title bar is extended into the client area so the backdrop runs
        // to the top of the window, which is where glass reads best.
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(DragStrip);

        _pages = new Dictionary<string, (string, Func<UIElement>)>
        {
            ["glass"] = ("Glass", () => new GlassPage()),
            ["buttons"] = ("Buttons", () => new ButtonsPage()),
            ["toggles"] = ("Toggles", () => new TogglesPage()),
            ["selection"] = ("Selection", () => new SelectionPage()),
            ["fields"] = ("Fields", () => new FieldsPage()),
            ["feedback"] = ("Feedback", () => new FeedbackPage()),
            ["menus"] = ("Menus", () => new MenusPage()),
            ["overlays"] = ("Overlays", () => new OverlaysPage()),
            ["sidebar-modes"] = ("Sidebar", () => new SidebarPage(Shell, Nav)),
            ["sidebar-rows"] = ("Sidebar", () => new SidebarPage(Shell, Nav)),
            ["accessibility"] = ("Accessibility", () => new AccessibilityPage()),
        };

        BuildOverflowMenu();

        Navigate("glass");
    }

    private void BuildOverflowMenu()
    {
        var reset = new GlisseMenuItem { Label = "Reset theme" };
        reset.Selected += (_, _) => SetTheme(ElementTheme.Default);

        var toggleSidebar = new GlisseMenuItem { Label = "Toggle sidebar  (Ctrl+B)" };
        toggleSidebar.Selected += (_, _) => Shell.ToggleSidebar();

        var about = new GlisseMenuItem { Label = "About Glisse", IsDestructive = false };
        about.Selected += (_, _) => Navigate("glass");

        OverflowMenu.Items.Add(toggleSidebar);
        OverflowMenu.Items.Add(reset);
        OverflowMenu.Items.Add(new GlisseMenuSeparator());
        OverflowMenu.Items.Add(about);
    }

    private void OnNavigate(object sender, string value)
    {
        Navigate(value);
    }

    private void Navigate(string value)
    {
        if (!_pages.TryGetValue(value, out var page))
        {
            return;
        }

        PageTitle.Title = page.Title;
        PageHost.Content = page.Build();
    }

    private void OnLightTheme(object? sender, EventArgs args)
    {
        SetTheme(ElementTheme.Light);
    }

    private void OnDarkTheme(object? sender, EventArgs args)
    {
        SetTheme(ElementTheme.Dark);
    }

    /// <summary>
    /// Every Glisse colour is a theme resource, so switching the root's theme
    /// re-tints the glass, the rims and the text in one go.
    /// </summary>
    private void SetTheme(ElementTheme theme)
    {
        Root.RequestedTheme = theme;
    }
}
