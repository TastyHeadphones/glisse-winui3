using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class ModalPage : UserControl
{
    private readonly bool _ready;

    public ModalPage()
    {
        InitializeComponent();

        Form.CSharp = """
            private void OnShow(object sender, RoutedEventArgs args)
            {
                FormModal.IsOpen = true;
            }

            private void OnAdd(object sender, RoutedEventArgs args)
            {
                FormModal.Close();
            }
            """;

        Long.Xaml = """
            <glisse:Modal x:Name="TermsModal" Title="Terms of use">
                <glisse:Modal.Action>
                    <glisse:Button Content="Done" Size="Small" Variant="Filled" Click="OnDone" />
                </glisse:Modal.Action>

                <StackPanel Spacing="14">
                    <!-- As much as there is. The body scrolls. -->
                </StackPanel>
            </glisse:Modal>
            """;

        for (var clause = 1; clause <= 14; clause++)
        {
            Clauses.Children.Add(new TextBlock
            {
                Text = $"{clause}. This is a clause of the kind nobody reads. It is here to make the body taller than "
                    + "the window, so that it scrolls between a header and a footer that stay where they are.",
                Style = (Style)Application.Current.Resources["DemoBodyStyle"],
            });
        }

        _ready = true;
        Apply();
    }

    private void OnShowForm(object sender, RoutedEventArgs args) => FormModal.IsOpen = true;

    private void OnCloseForm(object sender, RoutedEventArgs args) => FormModal.Close();

    private void OnShowLong(object sender, RoutedEventArgs args) => LongModal.IsOpen = true;

    private void OnCloseLong(object sender, RoutedEventArgs args) => LongModal.Close();

    private void OnPicked(object? sender, string? value) => Apply();

    private void OnToggled(object? sender, bool on) => Apply();

    private void Apply()
    {
        if (!_ready)
        {
            return;
        }

        var size = Enum.TryParse<GlisseSize>(SizePicker.Value, out var parsed) ? parsed : GlisseSize.Medium;

        FormModal.Size = size;
        FormModal.ShowCloseButton = CloseOption.IsOn;
        FormModal.IsDismissible = DismissOption.IsOn;

        Form.Xaml =
            "<glisse:Modal\n" +
            "    x:Name=\"FormModal\"\n" +
            "    Title=\"New event\"" +
            (size != GlisseSize.Medium ? $"\n    Size=\"{size}\"" : string.Empty) +
            (CloseOption.IsOn ? string.Empty : "\n    ShowCloseButton=\"False\"") +
            (DismissOption.IsOn ? string.Empty : "\n    IsDismissible=\"False\"") + ">\n" +
            "    <glisse:Modal.Footer>\n" +
            "        <StackPanel Orientation=\"Horizontal\" HorizontalAlignment=\"Right\" Spacing=\"8\">\n" +
            "            <glisse:Button Content=\"Cancel\" Click=\"OnCancel\" />\n" +
            "            <glisse:Button Content=\"Add\" Variant=\"Filled\" Click=\"OnAdd\" />\n" +
            "        </StackPanel>\n" +
            "    </glisse:Modal.Footer>\n\n" +
            "    <StackPanel Spacing=\"16\">\n" +
            "        <!-- None of these sets a Size: they take the modal's. -->\n" +
            "        <glisse:Input PlaceholderText=\"Title\" />\n" +
            "        <glisse:Select Value=\"home\"> ... </glisse:Select>\n" +
            "        <glisse:SegmentedControl Value=\"never\"> ... </glisse:SegmentedControl>\n" +
            "        <glisse:Stepper Minimum=\"0\" Maximum=\"12\" Value=\"2\" />\n" +
            "        <glisse:Checkbox Content=\"Remind me the day before\" IsChecked=\"True\" />\n" +
            "    </StackPanel>\n" +
            "</glisse:Modal>";
    }
}
