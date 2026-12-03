using Glisse.Demo.Shell;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class HomePage : UserControl
{
    private readonly IShell _shell;

    public HomePage(IShell shell)
    {
        _shell = shell;

        InitializeComponent();

        // The live controls need room beside the title; without it the title
        // has the picture to itself.
        SizeChanged += (_, args) =>
            Cluster.Visibility = args.NewSize.Width < 780 ? Visibility.Collapsed : Visibility.Visible;

        var heading = (Style)Application.Current.Resources["DemoSectionTitleStyle"];

        foreach (var category in Catalog.ByCategory)
        {
            Sections.Children.Add(new TextBlock
            {
                Text = category.Key,
                Style = heading,
                Margin = new Thickness(2, 14, 0, 0),
            });

            var tiles = new List<UIElement>();

            foreach (var info in category)
            {
                var tile = new ControlTile(info);
                tile.Chosen += (_, id) => _shell.Navigate(id);
                tiles.Add(tile);
            }

            Sections.Children.Add(new ItemsRepeater
            {
                ItemsSource = tiles,
                Layout = new UniformGridLayout
                {
                    MinItemWidth = 250,
                    MinItemHeight = 116,
                    MinRowSpacing = 12,
                    MinColumnSpacing = 12,
                    ItemsStretch = UniformGridLayoutItemsStretch.Fill,
                },
            });
        }
    }

    private void OnBrowse(object sender, RoutedEventArgs args)
    {
        _shell.Navigate("glass");
    }

    private async void OnGitHub(object sender, RoutedEventArgs args)
    {
        await Windows.System.Launcher.LaunchUriAsync(new Uri(Catalog.Repository));
    }
}
