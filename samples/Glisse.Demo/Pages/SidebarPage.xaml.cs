using Glisse.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

/// <summary>
/// Drives the window's real sidebar, so what the page says about collapse modes
/// and breakpoints can be seen happening rather than mocked up.
/// </summary>
public sealed partial class SidebarPage : UserControl
{
    private readonly SidebarProvider _shell;
    private readonly Sidebar _nav;

    public SidebarPage(SidebarProvider shell, Sidebar nav)
    {
        _shell = shell;
        _nav = nav;

        InitializeComponent();

        Modes.Value = nav.Collapsible switch
        {
            SidebarCollapsible.Offcanvas => "offcanvas",
            SidebarCollapsible.None => "none",
            _ => "icon",
        };

        Modes.ValueChanged += OnModeChanged;
        BreakpointStepper.Value = _shell.Breakpoint;
        BreakpointStepper.ValueChanged += OnBreakpointChanged;

        _shell.SidebarStateChanged += OnShellChanged;
        Unloaded += (_, _) => _shell.SidebarStateChanged -= OnShellChanged;

        DescribeBand();
    }

    private void OnModeChanged(object? sender, string? value)
    {
        _nav.Collapsible = value switch
        {
            "offcanvas" => SidebarCollapsible.Offcanvas,
            "none" => SidebarCollapsible.None,
            _ => SidebarCollapsible.Icon,
        };
    }

    private void OnBreakpointChanged(object? sender, double value)
    {
        _shell.Breakpoint = value;
        DescribeBand();
    }

    private void OnShellChanged(object? sender, EventArgs args)
    {
        DescribeBand();
    }

    private void DescribeBand()
    {
        BandText.Text = _shell.IsMobile
            ? $"The layout is {_shell.ActualWidth:F0} px wide, under the {_shell.Breakpoint:F0} px breakpoint, so the sidebar is an overlay."
            : $"The layout is {_shell.ActualWidth:F0} px wide, over the {_shell.Breakpoint:F0} px breakpoint, so the sidebar is docked.";
    }

    private void OnToggle(object sender, RoutedEventArgs args) => _shell.ToggleSidebar();

    private void OnSideStart(object sender, RoutedEventArgs args) => _nav.Side = SidebarSide.Start;

    private void OnSideEnd(object sender, RoutedEventArgs args) => _nav.Side = SidebarSide.End;
}
