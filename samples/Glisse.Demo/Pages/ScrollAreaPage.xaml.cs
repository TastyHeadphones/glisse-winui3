using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace Glisse.Demo.Pages;

public sealed partial class ScrollAreaPage : UserControl
{
    public ScrollAreaPage()
    {
        InitializeComponent();

        Basic.Xaml = """
            <Grid>
                <!-- Bar: how deep the bar over the top is. Foot: the same for
                     anything lying over the bottom. -->
                <glisse:ScrollArea Bar="64" Foot="28">
                    <StackPanel x:Name="Rows" />
                </glisse:ScrollArea>

                <glisse:Glass
                    Height="46"
                    Margin="10,10,10,0"
                    VerticalAlignment="Top"
                    CornerRadius="23"
                    Variant="Regular">
                    <TextBlock Text="Inbox" />
                </glisse:Glass>
            </Grid>
            """;

        Fill();
    }

    /// <summary>Enough rows, with enough colour in them, for the fade and the frost to show.</summary>
    private void Fill()
    {
        var mail = new (string From, string Subject, Color Colour)[]
        {
            ("Ada", "Your invoice is ready", Color.FromArgb(255, 0xFF, 0x5E, 0x57)),
            ("Grace", "Re: Thursday", Color.FromArgb(255, 0xFF, 0x9F, 0x0A)),
            ("Weekly digest", "Seven things worth a look", Color.FromArgb(255, 0x30, 0xD1, 0x58)),
            ("Katherine", "Welcome aboard", Color.FromArgb(255, 0x0A, 0x84, 0xFF)),
            ("Deliveries", "Your parcel is on its way", Color.FromArgb(255, 0xBF, 0x5A, 0xF2)),
            ("Security", "Your password was changed", Color.FromArgb(255, 0xFF, 0x37, 0x5F)),
            ("Margaret", "The trip, at last", Color.FromArgb(255, 0x64, 0xD2, 0xFF)),
            ("Receipts", "Thank you for your order", Color.FromArgb(255, 0xFF, 0xD6, 0x0A)),
            ("Ada", "Three new followers", Color.FromArgb(255, 0xFF, 0x5E, 0x57)),
            ("Backups", "Last night's backup finished", Color.FromArgb(255, 0x30, 0xD1, 0x58)),
            ("Storage", "You are nearly out of room", Color.FromArgb(255, 0xFF, 0x9F, 0x0A)),
            ("Grace", "Photos from Sunday", Color.FromArgb(255, 0x0A, 0x84, 0xFF)),
            ("Katherine", "One more thing", Color.FromArgb(255, 0xBF, 0x5A, 0xF2)),
            ("Travel", "Your itinerary", Color.FromArgb(255, 0x64, 0xD2, 0xFF)),
        };

        var body = (Style)Application.Current.Resources["DemoBodyStyle"];
        var caption = (Style)Application.Current.Resources["DemoCaptionStyle"];

        foreach (var (from, subject, colour) in mail)
        {
            var row = new Grid { Padding = new Thickness(6, 9, 6, 9), ColumnSpacing = 12 };

            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var avatar = new Border
            {
                Width = 34,
                Height = 34,
                CornerRadius = new CornerRadius(17),
                Background = new SolidColorBrush(colour),
                Child = new TextBlock
                {
                    Text = from[..1],
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(Microsoft.UI.Colors.White),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            };

            var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            text.Children.Add(new TextBlock { Text = from, Style = body, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
            text.Children.Add(new TextBlock { Text = subject, Style = caption });

            Grid.SetColumn(text, 1);
            row.Children.Add(avatar);
            row.Children.Add(text);

            Rows.Children.Add(row);
        }
    }
}
