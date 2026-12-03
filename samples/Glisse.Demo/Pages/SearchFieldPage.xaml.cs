using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class SearchFieldPage : UserControl
{
    private static readonly string[] Fruit =
    [
        "Apple", "Apricot", "Blackberry", "Cherry", "Fig", "Grapefruit",
        "Lemon", "Mango", "Peach", "Pear", "Plum", "Raspberry",
    ];

    public SearchFieldPage()
    {
        InitializeComponent();

        Basic.Xaml = """
            <glisse:SearchField PlaceholderText="Search fruit" TextChanged="OnTextChanged" />
            <StackPanel x:Name="Results" Spacing="6" />
            """;

        Basic.CSharp = """
            private void OnTextChanged(object? sender, string text)
            {
                Results.Children.Clear();

                foreach (var name in Fruit.Where(name => name.Contains(text, StringComparison.CurrentCultureIgnoreCase)))
                {
                    Results.Children.Add(new TextBlock { Text = name });
                }
            }
            """;

        Sizes.Xaml = """
            <glisse:SearchField Size="Small" />
            <glisse:SearchField Size="Medium" />
            <glisse:SearchField Size="Large" />
            """;

        Show(string.Empty);
    }

    private void OnTextChanged(object? sender, string text)
    {
        Show(text);
    }

    private void Show(string text)
    {
        if (Results is null)
        {
            return;
        }

        Results.Children.Clear();

        var matches = Fruit
            .Where(name => name.Contains(text, StringComparison.CurrentCultureIgnoreCase))
            .Take(4)
            .ToList();

        foreach (var name in matches)
        {
            Results.Children.Add(new TextBlock
            {
                Text = name,
                Style = (Style)Application.Current.Resources["DemoBodyStyle"],
            });
        }

        if (matches.Count == 0)
        {
            Results.Children.Add(new TextBlock
            {
                Text = "Nothing by that name",
                Style = (Style)Application.Current.Resources["DemoCaptionStyle"],
            });
        }
    }
}
