using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class SpinnerPage : UserControl
{
    public SpinnerPage()
    {
        InitializeComponent();

        Sizes.Xaml = """
            <glisse:Spinner Size="Small" />
            <glisse:Spinner Size="Medium" />
            <glisse:Spinner Size="Large" />
            """;

        InPlace.Xaml = """
            <StackPanel Orientation="Horizontal" Spacing="10">
                <glisse:Spinner Size="Small" AutomationProperties.Name="Syncing" />
                <TextBlock Text="Syncing 128 photos" />
            </StackPanel>

            <glisse:Button Content="Saving" Variant="Filled" IsLoading="True" />
            <glisse:Button Content="Loading" IsLoading="True" />
            """;
    }
}
