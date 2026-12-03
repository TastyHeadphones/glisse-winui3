using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class ComboboxPage : UserControl
{
    private readonly bool _ready;

    public ComboboxPage()
    {
        InitializeComponent();

        Basic.CSharp = """
            private void OnValueChanged(object? sender, string? value)
            {
                // The chosen item's Value, or null once the field is emptied.
            }
            """;

        Extras.Xaml = """
            <glisse:Combobox PlaceholderText="Assign to">
                <glisse:Combobox.Icon>
                    <FontIcon Glyph="&#xE77B;" />
                </glisse:Combobox.Icon>
                <glisse:Combobox.EmptyContent>
                    <TextBlock Text="Nobody by that name" />
                </glisse:Combobox.EmptyContent>
                <glisse:GlisseItem Label="Ada Lovelace" Value="ada" />
                <glisse:GlisseItem Label="Grace Hopper" Value="grace" />
                <glisse:GlisseItem Label="Katherine Johnson" Value="katherine" />
                <glisse:GlisseItem Label="Margaret Hamilton" Value="margaret" />
            </glisse:Combobox>
            """;

        _ready = true;
        Apply();
    }

    private void OnValueChanged(object? sender, string? value)
    {
        if (_ready)
        {
            Readout.Text = $"Value: {value ?? "(none)"}";
        }
    }

    private void OnPicked(object? sender, string? value) => Apply();

    private void OnToggled(object? sender, bool on) => Apply();

    private void Apply()
    {
        if (!_ready)
        {
            return;
        }

        var size = Enum.TryParse<GlisseSize>(SizePicker.Value, out var parsed) ? parsed : GlisseSize.Medium;

        Demo.Size = size;
        Demo.IsEnabled = !DisabledOption.IsOn;

        Basic.Xaml =
            "<glisse:Combobox\n" +
            "    PlaceholderText=\"Choose a country\"" +
            (size != GlisseSize.Medium ? $"\n    Size=\"{size}\"" : string.Empty) +
            (DisabledOption.IsOn ? "\n    IsEnabled=\"False\"" : string.Empty) + "\n" +
            "    ValueChanged=\"OnValueChanged\">\n" +
            "    <glisse:GlisseItem Label=\"Argentina\" Value=\"ar\" />\n" +
            "    <glisse:GlisseItem Label=\"Australia\" Value=\"au\" />\n" +
            "    <glisse:GlisseItem Label=\"Brazil\" Value=\"br\" />\n" +
            "    <!-- ... -->\n" +
            "</glisse:Combobox>";
    }
}
