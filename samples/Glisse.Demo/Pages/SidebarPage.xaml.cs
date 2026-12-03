using Glisse.Controls;
using Glisse.Demo.Shell;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class SidebarPage : UserControl
{
    private readonly IShell _shell;
    private readonly bool _ready;

    public SidebarPage(IShell shell)
    {
        _shell = shell;

        InitializeComponent();

        InLayout.Xaml = """
            <glisse:SidebarProvider>
                <Grid>
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width="Auto" />
                        <ColumnDefinition Width="*" />
                    </Grid.ColumnDefinitions>

                    <glisse:Sidebar Collapsible="Icon" SelectedValue="inbox" SelectionChanged="OnSelection">
                        <Grid>
                            <Grid.RowDefinitions>
                                <RowDefinition Height="*" />
                                <RowDefinition Height="Auto" />
                            </Grid.RowDefinitions>

                            <glisse:SidebarContent>
                                <glisse:SidebarGroup Label="Mailboxes">
                                    <glisse:SidebarMenu>
                                        <glisse:SidebarMenuItem>
                                            <glisse:SidebarMenuButton Content="Inbox" Value="inbox" Tooltip="Inbox">
                                                <glisse:SidebarMenuButton.Icon>
                                                    <FontIcon Glyph="&#xE715;" />
                                                </glisse:SidebarMenuButton.Icon>
                                            </glisse:SidebarMenuButton>
                                        </glisse:SidebarMenuItem>
                                        <!-- Drafts, Sent, Archive ... -->
                                    </glisse:SidebarMenu>
                                </glisse:SidebarGroup>
                            </glisse:SidebarContent>

                            <glisse:SidebarFooter Grid.Row="1">
                                <!-- Trash -->
                            </glisse:SidebarFooter>
                        </Grid>
                    </glisse:Sidebar>

                    <glisse:SidebarInset Grid.Column="1">
                        <StackPanel Orientation="Horizontal">
                            <glisse:SidebarTrigger />
                            <TextBlock Text="Inbox" />
                        </StackPanel>
                    </glisse:SidebarInset>
                </Grid>
            </glisse:SidebarProvider>
            """;

        InLayout.CSharp = """
            // The provider owns the state. Anything can read or change it.
            Provider.IsSidebarOpen = false;
            Provider.ToggleSidebar();

            private void OnSelection(object? sender, string value)
            {
                // The Value of the row that was pressed.
            }
            """;

        Rows.Xaml = """
            <glisse:SidebarMenuItem>
                <glisse:SidebarMenuButton Content="Small" Size="Small" Value="small" />
            </glisse:SidebarMenuItem>

            <!-- A badge, or an action, goes in Trailing. -->
            <glisse:SidebarMenuItem>
                <glisse:SidebarMenuItem.Trailing>
                    <glisse:SidebarMenuBadge Content="4" />
                </glisse:SidebarMenuItem.Trailing>
                <glisse:SidebarMenuItem.Content>
                    <glisse:SidebarMenuButton Content="With a badge" Value="badge" />
                </glisse:SidebarMenuItem.Content>
            </glisse:SidebarMenuItem>

            <!-- Rows under a row. -->
            <glisse:SidebarMenuItem IsCollapsible="True" IsExpanded="True">
                <glisse:SidebarMenuItem.SubMenu>
                    <glisse:SidebarMenuSub>
                        <glisse:SidebarMenuSubItem>
                            <glisse:SidebarMenuSubButton Content="First" Value="first" />
                        </glisse:SidebarMenuSubItem>
                    </glisse:SidebarMenuSub>
                </glisse:SidebarMenuItem.SubMenu>
                <glisse:SidebarMenuItem.Content>
                    <glisse:SidebarMenuButton Content="With rows under it" />
                </glisse:SidebarMenuItem.Content>
            </glisse:SidebarMenuItem>
            """;

        OwnWindow.CSharp = """
            // SidebarProvider.ToggleSidebar is what the trigger and Ctrl+B call.
            Provider.ToggleSidebar();

            // What closing means is the sidebar's own business.
            Sidebar.Collapsible = SidebarCollapsible.Offcanvas;
            """;

        WindowModePicker.Value = _shell.Navigation.Collapsible == SidebarCollapsible.Offcanvas ? "Offcanvas" : "Icon";

        MiniProvider.SidebarStateChanged += (_, _) =>
        {
            if (OpenOption.IsOn != MiniProvider.IsSidebarOpen)
            {
                OpenOption.IsOn = MiniProvider.IsSidebarOpen;
            }
        };

        _ready = true;
    }

    private void OnMiniSelection(object? sender, string value)
    {
        MiniTitle.Text = char.ToUpperInvariant(value[0]) + value[1..];
    }

    private void OnPicked(object? sender, string? value)
    {
        if (!_ready)
        {
            return;
        }

        MiniSidebar.Collapsible = Enum.TryParse<SidebarCollapsible>(ModePicker.Value, out var mode)
            ? mode
            : SidebarCollapsible.Icon;

        var end = SidePicker.Value == "End";

        MiniSidebar.Side = end ? SidebarSide.End : SidebarSide.Start;
        Grid.SetColumn(MiniSidebar, end ? 2 : 0);
    }

    private void OnOpenToggled(object? sender, bool on)
    {
        if (_ready && MiniProvider.IsSidebarOpen != on)
        {
            MiniProvider.IsSidebarOpen = on;
        }
    }

    private void OnToggleWindowSidebar(object sender, RoutedEventArgs args)
    {
        _shell.Layout.ToggleSidebar();
    }

    private void OnWindowModePicked(object? sender, string? value)
    {
        if (_ready)
        {
            _shell.Navigation.Collapsible = value == "Offcanvas"
                ? SidebarCollapsible.Offcanvas
                : SidebarCollapsible.Icon;
        }
    }
}
