using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class InputPage : UserControl
{
    private readonly bool _ready;

    public InputPage()
    {
        InitializeComponent();

        Basic.CSharp = """
            private void OnTextChanged(object? sender, string text)
            {
                // Raised on every keystroke, with the whole text.
            }
            """;

        Slots.Xaml = """
            <glisse:Input PlaceholderText="name@example.com">
                <glisse:Input.Icon>
                    <FontIcon Glyph="&#xE715;" />
                </glisse:Input.Icon>
            </glisse:Input>

            <glisse:Input PlaceholderText="Distance" Text="42">
                <glisse:Input.Trailing>
                    <TextBlock Text="km" VerticalAlignment="Center" />
                </glisse:Input.Trailing>
            </glisse:Input>

            <glisse:Input IsClearable="True" Text="Press the cross to empty me" />
            """;

        _ready = true;
        Apply();
    }

    private void OnTextChanged(object? sender, string text)
    {
        if (_ready)
        {
            Readout.Text = text.Length == 0 ? "Text: (empty)" : $"Text: {text}";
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
        Demo.IsClearable = ClearableOption.IsOn;
        Demo.IsEnabled = !DisabledOption.IsOn;
        Demo.Icon = IconOption.IsOn ? new FontIcon { Glyph = "" } : null;

        var attributes = "PlaceholderText=\"Your name\""
            + (size != GlisseSize.Medium ? $" Size=\"{size}\"" : string.Empty)
            + (ClearableOption.IsOn ? " IsClearable=\"True\"" : string.Empty)
            + (DisabledOption.IsOn ? " IsEnabled=\"False\"" : string.Empty)
            + " TextChanged=\"OnTextChanged\"";

        Basic.Xaml = IconOption.IsOn
            ? $"<glisse:Input {attributes}>\n" +
              "    <glisse:Input.Icon>\n" +
              "        <FontIcon Glyph=\"&#xE77B;\" />\n" +
              "    </glisse:Input.Icon>\n" +
              "</glisse:Input>"
            : $"<glisse:Input {attributes} />";
    }
}
