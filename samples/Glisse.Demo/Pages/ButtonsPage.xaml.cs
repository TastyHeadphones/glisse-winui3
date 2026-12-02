using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Pages;

public sealed partial class ButtonsPage : UserControl
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };

    public ButtonsPage()
    {
        InitializeComponent();

        _timer.Tick += (_, _) =>
        {
            _timer.Stop();
            SaveButton.IsLoading = false;
            SaveStatus.Text = "Saved";
        };
    }

    private void OnSave(object sender, RoutedEventArgs args)
    {
        SaveStatus.Text = string.Empty;
        SaveButton.IsLoading = true;
        _timer.Start();
    }
}
