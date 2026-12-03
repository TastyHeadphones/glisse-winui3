using Glisse.Controls;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class MenuPage : UserControl
{
    private readonly bool _ready;

    public MenuPage()
    {
        InitializeComponent();

        Basic.CSharp = """
            private void OnChosen(object? sender, EventArgs args)
            {
                var item = (GlisseMenuItem)sender!;
                // item.Label is what was chosen. An item also takes a Command.
            }
            """;

        Context.Xaml = """
            <glisse:ContextMenu>
                <glisse:ContextMenu.Items>
                    <glisse:GlisseMenuItem Label="Open" Selected="OnChosen" />
                    <glisse:GlisseMenuItem Label="Open in new window" Selected="OnChosen" />
                    <glisse:GlisseMenuSeparator />
                    <glisse:GlisseMenuItem Label="Copy" Selected="OnChosen" />
                    <glisse:GlisseMenuItem Label="Paste" Selected="OnChosen" />
                    <glisse:GlisseMenuSeparator />
                    <glisse:GlisseMenuItem Label="Delete" IsDestructive="True" Selected="OnChosen" />
                </glisse:ContextMenu.Items>

                <!-- Whatever the menu belongs to. -->
                <glisse:Glass CornerRadius="26" Variant="Regular">
                    <TextBlock Text="Right-click anywhere in here" />
                </glisse:Glass>
            </glisse:ContextMenu>
            """;

        _ready = true;
        Apply();
    }

    private void OnChosen(object? sender, EventArgs args)
    {
        if (sender is GlisseMenuItem item)
        {
            Readout.Text = $"Chose {item.Label}";
        }
    }

    private void OnContextChosen(object? sender, EventArgs args)
    {
        if (sender is GlisseMenuItem item)
        {
            ContextReadout.Text = $"Chose {item.Label}";
        }
    }

    private void OnPicked(object? sender, string? value) => Apply();

    private void Apply()
    {
        if (!_ready)
        {
            return;
        }

        var start = AlignmentPicker.Value == "Start";
        Demo.Alignment = start ? PopupAlignment.Start : PopupAlignment.End;

        Basic.Xaml =
            "<glisse:Menu" + (start ? " Alignment=\"Start\"" : string.Empty) + ">\n" +
            "    <glisse:GlisseMenuItem Label=\"Rename\" Selected=\"OnChosen\">\n" +
            "        <glisse:GlisseMenuItem.Icon>\n" +
            "            <FontIcon Glyph=\"&#xE8AC;\" />\n" +
            "        </glisse:GlisseMenuItem.Icon>\n" +
            "    </glisse:GlisseMenuItem>\n" +
            "    <glisse:GlisseMenuItem Label=\"Duplicate\" Selected=\"OnChosen\" />\n" +
            "    <glisse:GlisseMenuItem Label=\"Move to\" IsEnabled=\"False\" />\n" +
            "    <glisse:GlisseMenuSeparator />\n" +
            "    <glisse:GlisseMenuItem Label=\"Delete\" IsDestructive=\"True\" Selected=\"OnChosen\" />\n" +
            "</glisse:Menu>";
    }
}
