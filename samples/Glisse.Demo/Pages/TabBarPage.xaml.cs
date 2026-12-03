using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Glisse.Demo.Pages;

public sealed partial class TabBarPage : UserControl
{
    private readonly bool _ready;

    public TabBarPage()
    {
        InitializeComponent();

        Basic.Xaml = """
            <glisse:TabBar Value="home" ValueChanged="OnValueChanged">
                <glisse:GlisseItem Label="Home" Value="home">
                    <glisse:GlisseItem.Icon>
                        <FontIcon Glyph="&#xE80F;" />
                    </glisse:GlisseItem.Icon>
                </glisse:GlisseItem>
                <glisse:GlisseItem Label="Search" Value="search">
                    <glisse:GlisseItem.Icon>
                        <FontIcon Glyph="&#xE721;" />
                    </glisse:GlisseItem.Icon>
                </glisse:GlisseItem>
                <!-- Library, Profile ... -->
            </glisse:TabBar>
            """;

        Basic.CSharp = """
            private void OnValueChanged(object? sender, string? value)
            {
                // Swap the page for the tab that was chosen.
            }
            """;

        Floating.Xaml = """
            <Grid>
                <ScrollViewer>
                    <!-- Leave room at the bottom so the last row clears the bar. -->
                    <StackPanel Padding="14,14,14,96" />
                </ScrollViewer>

                <glisse:TabBar
                    Margin="0,0,0,14"
                    HorizontalAlignment="Center"
                    VerticalAlignment="Bottom"
                    Value="feed">
                    <!-- items -->
                </glisse:TabBar>
            </Grid>
            """;

        FillFeed();
        _ready = true;
    }

    private void OnValueChanged(object? sender, string? value)
    {
        if (_ready)
        {
            Readout.Text = $"Value: {value}";
        }
    }

    /// <summary>Cards with some colour in them, so there is something for the bar to frost.</summary>
    private void FillFeed()
    {
        var cards = new (string Title, string Note, Color From, Color To)[]
        {
            ("Morning run", "5.2 km along the river", Color.FromArgb(255, 0xFF, 0x7A, 0x59), Color.FromArgb(255, 0xFF, 0xC3, 0x71)),
            ("Lunch with Sam", "12:30 at the corner place", Color.FromArgb(255, 0x36, 0xD1, 0xDC), Color.FromArgb(255, 0x5B, 0x86, 0xE5)),
            ("Design review", "Bring the new sidebar", Color.FromArgb(255, 0xA1, 0x8C, 0xD1), Color.FromArgb(255, 0xFB, 0xC2, 0xEB)),
            ("Pick up the bike", "Before six", Color.FromArgb(255, 0x43, 0xE9, 0x7B), Color.FromArgb(255, 0x38, 0xF9, 0xD7)),
            ("Call home", "It has been a while", Color.FromArgb(255, 0xF0, 0x93, 0xFB), Color.FromArgb(255, 0xF5, 0x57, 0x6C)),
            ("Read", "Two chapters, no phone", Color.FromArgb(255, 0x4F, 0xAC, 0xFE), Color.FromArgb(255, 0x00, 0xF2, 0xFE)),
            ("Water the plants", "The fern first", Color.FromArgb(255, 0xFA, 0x70, 0x9A), Color.FromArgb(255, 0xFE, 0xE1, 0x40)),
        };

        foreach (var card in cards)
        {
            var fill = new LinearGradientBrush
            {
                StartPoint = new Windows.Foundation.Point(0, 0),
                EndPoint = new Windows.Foundation.Point(1, 1),
            };

            fill.GradientStops.Add(new GradientStop { Color = card.From, Offset = 0 });
            fill.GradientStops.Add(new GradientStop { Color = card.To, Offset = 1 });

            var text = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Bottom };

            text.Children.Add(new TextBlock
            {
                Text = card.Title,
                FontSize = 16,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Microsoft.UI.Colors.White),
            });

            text.Children.Add(new TextBlock
            {
                Text = card.Note,
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromArgb(0xD9, 0xFF, 0xFF, 0xFF)),
            });

            Feed.Children.Add(new Border
            {
                Height = 92,
                Padding = new Thickness(16),
                CornerRadius = new CornerRadius(20),
                Background = fill,
                Child = text,
            });
        }
    }
}
