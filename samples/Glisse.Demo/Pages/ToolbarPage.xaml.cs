using Glisse.Controls;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class ToolbarPage : UserControl
{
    public ToolbarPage()
    {
        InitializeComponent();

        Basic.Xaml = """
            <glisse:Toolbar>
                <glisse:ToolbarTitle Title="Untitled" Subtitle="Edited just now" />
                <glisse:ToolbarSpacer />

                <glisse:ToolbarGroup>
                    <glisse:ToolbarItem Label="Bold" IsPressed="True" Selected="OnFormat">
                        <glisse:ToolbarItem.Icon>
                            <FontIcon Glyph="&#xE8DD;" />
                        </glisse:ToolbarItem.Icon>
                    </glisse:ToolbarItem>
                    <!-- Italic, Underline ... -->
                </glisse:ToolbarGroup>

                <glisse:ToolbarGroup>
                    <glisse:ToolbarItem Label="Undo" Selected="OnAction">
                        <glisse:ToolbarItem.Icon>
                            <FontIcon Glyph="&#xE7A7;" />
                        </glisse:ToolbarItem.Icon>
                    </glisse:ToolbarItem>
                    <glisse:ToolbarItem Label="Redo" IsEnabled="False">
                        <glisse:ToolbarItem.Icon>
                            <FontIcon Glyph="&#xE7A6;" />
                        </glisse:ToolbarItem.Icon>
                    </glisse:ToolbarItem>
                </glisse:ToolbarGroup>
            </glisse:Toolbar>
            """;

        Basic.CSharp = """
            // IsPressed is the item's own state: the page decides when it flips.
            private void OnFormat(object? sender, EventArgs args)
            {
                var item = (ToolbarItem)sender!;
                item.IsPressed = !item.IsPressed;
            }
            """;

        Mixed.Xaml = """
            <glisse:Toolbar>
                <glisse:ToolbarTitle Title="Library" Subtitle="128 items" />
                <glisse:ToolbarSpacer />
                <glisse:SearchField Width="200" />
                <glisse:ToolbarGroup>
                    <!-- Grid, List -->
                </glisse:ToolbarGroup>
                <glisse:Menu>
                    <glisse:GlisseMenuItem Label="Sort by name" />
                    <glisse:GlisseMenuItem Label="Sort by date" />
                    <glisse:GlisseMenuSeparator />
                    <glisse:GlisseMenuItem Label="Select all" />
                </glisse:Menu>
            </glisse:Toolbar>
            """;
    }

    private void OnFormat(object? sender, EventArgs args)
    {
        if (sender is ToolbarItem item)
        {
            item.IsPressed = !item.IsPressed;
            Readout.Text = $"{item.Label} is {(item.IsPressed ? "on" : "off")}.";
        }
    }

    private void OnAction(object? sender, EventArgs args)
    {
        if (sender is ToolbarItem item)
        {
            Readout.Text = $"{item.Label} was pressed.";
        }
    }
}
