using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class DialogPage : UserControl
{
    public DialogPage()
    {
        InitializeComponent();

        Confirm.Xaml = """
            <glisse:Button Content="Delete project" Click="OnShow" />

            <glisse:Dialog
                x:Name="ConfirmDialog"
                Title="Delete this project?"
                Description="This cannot be undone.">
                <glisse:Dialog.Actions>
                    <glisse:Button Content="Cancel" Click="OnCancel" />
                    <glisse:Button Content="Delete" Variant="Filled" IsDestructive="True" Click="OnDelete" />
                </glisse:Dialog.Actions>
            </glisse:Dialog>
            """;

        Confirm.CSharp = """
            private void OnShow(object sender, RoutedEventArgs args)
            {
                ConfirmDialog.IsOpen = true;
            }

            private void OnDelete(object sender, RoutedEventArgs args)
            {
                // An action is an ordinary button: it does its work, then
                // closes the dialog itself.
                ConfirmDialog.Close();
            }
            """;

        Stacked.Xaml = """
            <glisse:Dialog Title="Where should it go?" Description="Pick a place for it.">
                <glisse:Dialog.Actions>
                    <glisse:Button Content="Inbox" Variant="Filled" />
                    <glisse:Button Content="Archive" />
                    <glisse:Button Content="Projects" />
                </glisse:Dialog.Actions>
            </glisse:Dialog>
            """;

        Alert.Xaml = """
            <glisse:Dialog
                Title="Your session has expired"
                Description="Escape and a press outside will not close this one."
                IsDismissible="False">
                <glisse:Dialog.Actions>
                    <glisse:Button Content="Sign in again" Variant="Filled" />
                </glisse:Dialog.Actions>
            </glisse:Dialog>
            """;

        Custom.Xaml = """
            <glisse:Dialog Title="Rename" Description="Give it a name you will recognise later.">
                <glisse:Dialog.Actions>
                    <glisse:Button Content="Cancel" />
                    <glisse:Button Content="Save" Variant="Filled" />
                </glisse:Dialog.Actions>

                <glisse:Input PlaceholderText="Name" Text="Untitled" IsClearable="True" />
            </glisse:Dialog>
            """;
    }

    private void OnShowConfirm(object sender, RoutedEventArgs args) => ConfirmDialog.IsOpen = true;

    private void OnConfirmCancel(object sender, RoutedEventArgs args)
    {
        ConfirmDialog.Close();
        ConfirmReadout.Text = "Kept the project";
    }

    private void OnConfirmDelete(object sender, RoutedEventArgs args)
    {
        ConfirmDialog.Close();
        ConfirmReadout.Text = "Deleted the project";
    }

    private void OnShowStacked(object sender, RoutedEventArgs args) => StackedDialog.IsOpen = true;

    private void OnStackedChosen(object sender, RoutedEventArgs args)
    {
        StackedDialog.Close();
        StackedReadout.Text = $"Moved it to {((Glisse.Controls.Button)sender).Content}";
    }

    private void OnShowAlert(object sender, RoutedEventArgs args) => AlertDialog.IsOpen = true;

    private void OnAlertAnswered(object sender, RoutedEventArgs args) => AlertDialog.Close();

    private void OnShowRename(object sender, RoutedEventArgs args) => RenameDialog.IsOpen = true;

    private void OnRenameCancel(object sender, RoutedEventArgs args) => RenameDialog.Close();

    private void OnRenameSave(object sender, RoutedEventArgs args)
    {
        RenameDialog.Close();
        RenameReadout.Text = $"Name: {(RenameInput.Text.Length == 0 ? "Untitled" : RenameInput.Text)}";
    }
}
