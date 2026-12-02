using GlisseControls = Glisse.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class OverlaysPage : UserControl
{
    public OverlaysPage()
    {
        InitializeComponent();

        BuildDialogActions();
        FillSheetRows();
    }

    /// <summary>
    /// A dialog's actions are elements, not strings, so each one is an ordinary
    /// Glisse button that can be styled and wired like any other.
    /// </summary>
    private void BuildDialogActions()
    {
        ConfirmDialog.Actions.Add(Action("Cancel", () =>
        {
            ConfirmDialog.Close();
            Outcome.Text = "Cancelled the delete";
        }));

        ConfirmDialog.Actions.Add(Action("Delete", () =>
        {
            ConfirmDialog.Close();
            Outcome.Text = "Deleted the project";
        }, destructive: true, filled: true));

        foreach (var where in new[] { "Inbox", "Archive", "Projects" })
        {
            var label = where;
            StackedActionsDialog.Actions.Add(Action(label, () =>
            {
                StackedActionsDialog.Close();
                Outcome.Text = $"Moved it to {label}";
            }));
        }

        AlertDialog.Actions.Add(Action("Sign in again", () =>
        {
            AlertDialog.Close();
            Outcome.Text = "Signed in again";
        }, filled: true));

        SecondDialog.Actions.Add(Action("Close", () => SecondDialog.Close()));

        SettingsModal.Footer = Action("Done", () =>
        {
            SettingsModal.Close();
            Outcome.Text = "Saved the settings";
        }, filled: true);

        LargeModal.Footer = Action("Done", () => LargeModal.Close(), filled: true);

        SnapSheet.ActiveSnapIndexChanged += (_, index) =>
            Outcome.Text = $"The sheet came to rest at height {index + 1} of 3";
    }

    private GlisseControls.Button Action(
        string label,
        Action invoke,
        bool destructive = false,
        bool filled = false)
    {
        var button = new GlisseControls.Button
        {
            Content = label,
            IsDestructive = destructive,
            Variant = filled ? GlisseControls.ButtonVariant.Filled : GlisseControls.ButtonVariant.Glass,
        };

        button.Click += (_, _) => invoke();
        return button;
    }

    private void FillSheetRows()
    {
        foreach (var row in new[]
        {
            "AirDrop", "Messages", "Mail", "Notes", "Reminders", "Files",
            "Copy", "Add to Reading List", "Print", "Save to Photos",
            "Add Bookmark", "Find on Page", "Add to Home Screen",
        })
        {
            SheetRows.Children.Add(new TextBlock
            {
                Text = row,
                FontSize = 15,
                Padding = new Thickness(6, 8, 6, 8),
            });
        }
    }

    private void OnShowDialog(object sender, RoutedEventArgs args) => ConfirmDialog.IsOpen = true;

    private void OnShowStackedDialog(object sender, RoutedEventArgs args) =>
        StackedActionsDialog.IsOpen = true;

    private void OnShowAlert(object sender, RoutedEventArgs args) => AlertDialog.IsOpen = true;

    /// <summary>Opens one dialog on top of another, so the stacked look can be seen.</summary>
    private void OnShowStacked(object sender, RoutedEventArgs args)
    {
        ConfirmDialog.IsOpen = true;
        SecondDialog.IsOpen = true;
    }

    private void OnShowModal(object sender, RoutedEventArgs args) => SettingsModal.IsOpen = true;

    private void OnShowLargeModal(object sender, RoutedEventArgs args) => LargeModal.IsOpen = true;

    private void OnShowSheet(object sender, RoutedEventArgs args) => SnapSheet.IsOpen = true;

    private void OnShowPlainSheet(object sender, RoutedEventArgs args) => PlainSheet.IsOpen = true;

    private void OnClosePlainSheet(object sender, RoutedEventArgs args) => PlainSheet.IsOpen = false;

    private void OnShowFullSheet(object sender, RoutedEventArgs args) => FullSheet.IsOpen = true;
}
