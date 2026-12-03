using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace Glisse.Demo.Shell;

/// <summary>A tile on the home page that opens one control's page.</summary>
public sealed partial class ControlTile : UserControl
{
    private readonly string _id;

    internal ControlTile(ControlInfo info)
    {
        _id = info.Id;

        InitializeComponent();

        Icon.Glyph = info.Glyph;
        TitleText.Text = info.Title;
        SummaryText.Text = info.Summary;

        AutomationProperties.SetName(Tile, info.Title);
        AutomationProperties.SetAutomationId(Tile, $"Tile_{info.Id}");
    }

    /// <summary>Raised with the control's id when the tile is pressed.</summary>
    internal event EventHandler<string>? Chosen;

    private void OnClick(object sender, RoutedEventArgs args)
    {
        Chosen?.Invoke(this, _id);
    }
}
