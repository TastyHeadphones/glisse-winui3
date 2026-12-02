using Glisse.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class MenusPage : UserControl
{
    public MenusPage()
    {
        InitializeComponent();

        FillMenu(EndMenu.Items);
        FillMenu(StartMenu.Items);
        FillContextMenu(Context.Items);
        FillRows();
    }

    private void FillMenu(GlisseMenuItemCollection items)
    {
        items.Add(Action("Rename", ""));
        items.Add(Action("Duplicate", ""));
        items.Add(Action("Move to…", ""));
        items.Add(new GlisseMenuSeparator());
        items.Add(Action("Delete", "", destructive: true));
    }

    private void FillContextMenu(GlisseMenuItemCollection items)
    {
        items.Add(Action("Open", ""));
        items.Add(Action("Open in new window", ""));
        items.Add(new GlisseMenuSeparator());
        items.Add(Action("Copy", ""));
        items.Add(Action("Paste", ""));
        items.Add(new GlisseMenuSeparator());
        items.Add(Action("Delete", "", destructive: true));
    }

    private GlisseMenuItem Action(string label, string glyph, bool destructive = false)
    {
        var item = new GlisseMenuItem
        {
            Label = label,
            IsDestructive = destructive,
            Icon = new FontIcon { Glyph = glyph, FontSize = 14 },
        };

        item.Selected += (_, _) => MenuStatus.Text = $"Chose {label}";
        return item;
    }

    /// <summary>Enough rows for the scroll area to have something to fade.</summary>
    private void FillRows()
    {
        var subjects = new[]
        {
            "Your invoice is ready", "Re: Thursday", "Weekly digest", "Welcome aboard",
            "Delivery on its way", "Password changed", "New sign-in", "Your receipt",
            "Three new followers", "Backup finished", "Storage almost full", "Trip summary",
        };

        foreach (var subject in subjects)
        {
            // Foreground is an inherited property, so the row takes the
            // section's Glisse foreground without being told.
            Rows.Children.Add(new TextBlock
            {
                Text = subject,
                FontSize = 14,
                Padding = new Thickness(10, 8, 10, 8),
            });
        }
    }
}
