using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class SheetPage : UserControl
{
    public SheetPage()
    {
        InitializeComponent();

        Snaps.Xaml = """
            <glisse:Sheet x:Name="ShareSheet" Title="Share" ActiveSnapIndexChanged="OnSnapChanged">
                <!-- Least first. 1 or less is a fraction of the window's
                     height; anything above 1 is a number of pixels. -->
                <glisse:Sheet.SnapPoints>
                    <x:Double>0.32</x:Double>
                    <x:Double>0.6</x:Double>
                    <x:Double>0.92</x:Double>
                </glisse:Sheet.SnapPoints>

                <StackPanel>
                    <!-- rows -->
                </StackPanel>
            </glisse:Sheet>
            """;

        Snaps.CSharp = """
            private void OnShare(object sender, RoutedEventArgs args)
            {
                ShareSheet.IsOpen = true;
            }

            private void OnSnapChanged(object? sender, int index)
            {
                // Where the sheet came to rest. Set ActiveSnapIndex to move it.
            }
            """;

        Plain.Xaml = """
            <glisse:Sheet Title="A note" ShowCloseButton="True">
                <StackPanel Spacing="16">
                    <TextBlock Text="With no snap points the sheet simply fits what is in it." />
                    <glisse:Button Content="Done" Variant="Filled" />
                </StackPanel>
            </glisse:Sheet>
            """;

        Full.Xaml = """
            <glisse:Sheet Title="Full width" IsFullWidth="True">
                <glisse:Sheet.SnapPoints>
                    <x:Double>0.45</x:Double>
                    <x:Double>0.9</x:Double>
                </glisse:Sheet.SnapPoints>
                <!-- content -->
            </glisse:Sheet>
            """;

        foreach (var row in new[]
        {
            "AirDrop", "Messages", "Mail", "Notes", "Reminders", "Files", "Copy link",
            "Add to reading list", "Print", "Save image", "Add bookmark", "Find on page",
        })
        {
            ShareRows.Children.Add(new TextBlock
            {
                Text = row,
                Padding = new Thickness(6, 9, 6, 9),
                Style = (Style)Application.Current.Resources["DemoBodyStyle"],
            });
        }
    }

    private void OnShowSnaps(object sender, RoutedEventArgs args)
    {
        SnapSheet.ActiveSnapIndex = 0;
        SnapSheet.IsOpen = true;
        SnapReadout.Text = "Resting at height 1 of 3";
    }

    private void OnSnapChanged(object? sender, int index)
    {
        SnapReadout.Text = $"Resting at height {index + 1} of 3";
    }

    private void OnShowPlain(object sender, RoutedEventArgs args) => PlainSheet.IsOpen = true;

    private void OnClosePlain(object sender, RoutedEventArgs args) => PlainSheet.Close();

    private void OnShowFull(object sender, RoutedEventArgs args) => FullSheet.IsOpen = true;
}
