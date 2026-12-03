using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace Glisse.Demo.Shell;

/// <summary>One of the gallery's scenes, scaled to fill whatever it is behind.</summary>
public sealed partial class Wallpaper : UserControl
{
    private FrameworkElement? _shown;

    public Wallpaper()
    {
        InitializeComponent();
        Show();
    }

    public static readonly DependencyProperty SceneProperty = DependencyProperty.Register(
        nameof(Scene),
        typeof(Scene),
        typeof(Wallpaper),
        new PropertyMetadata(Scene.Aurora, (sender, _) => ((Wallpaper)sender).Show()));

    public Scene Scene
    {
        get => (Scene)GetValue(SceneProperty);
        set => SetValue(SceneProperty, value);
    }

    /// <summary>
    /// A picture has no size of its own: it takes the size of what it is
    /// behind. Reporting the scaled canvas instead would let the backdrop
    /// decide how tall a stage is.
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        base.MeasureOverride(availableSize);
        return new Size(0, 0);
    }

    private void Show()
    {
        if (_shown is not null)
        {
            _shown.Visibility = Visibility.Collapsed;
        }

        // FindName is what realises an element marked x:Load="False".
        _shown = FindName($"{Scene}Scene") as FrameworkElement;

        if (_shown is not null)
        {
            _shown.Visibility = Visibility.Visible;
        }
    }
}
