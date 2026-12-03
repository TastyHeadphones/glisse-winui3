using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.UI;

namespace Glisse.Demo.Pages;

public sealed partial class GlassPage : UserControl
{
    private readonly bool _ready;
    private Point _grip;
    private bool _dragging;

    public GlassPage()
    {
        InitializeComponent();

        // Handled presses too: the glass takes the press for its own flex, and
        // the page still wants it for the drag.
        LensGlass.AddHandler(PointerPressedEvent, new PointerEventHandler(OnLensPressed), true);
        LensGlass.AddHandler(PointerMovedEvent, new PointerEventHandler(OnLensMoved), true);
        LensGlass.AddHandler(PointerReleasedEvent, new PointerEventHandler(OnLensReleased), true);
        LensGlass.AddHandler(PointerCaptureLostEvent, new PointerEventHandler(OnLensReleased), true);
        Field.SizeChanged += (_, _) => PlaceLens(Canvas.GetLeft(LensGlass), Canvas.GetTop(LensGlass));

        Variants.Xaml = """
            <glisse:Glass Variant="Control" CornerRadius="24" Padding="16">
                <TextBlock Text="Control" />
            </glisse:Glass>

            <glisse:Glass Variant="Regular" CornerRadius="24" Padding="16">
                <TextBlock Text="Regular" />
            </glisse:Glass>

            <glisse:Glass Variant="Clear" CornerRadius="24" Padding="16">
                <TextBlock Text="Clear" />
            </glisse:Glass>
            """;

        _ready = true;
        ApplyPane();
        ApplyLens();
    }

    private void OnPicked(object? sender, string? value) => ApplyPane();

    private void OnSlid(object? sender, double value) => ApplyPane();

    private void OnLensSlid(object? sender, double value) => ApplyLens();

    private void ApplyPane()
    {
        if (!_ready)
        {
            return;
        }

        var variant = Enum.TryParse<GlassVariant>(VariantPicker.Value, out var parsed) ? parsed : GlassVariant.Regular;
        var blur = Math.Round(BlurSlider.Value);
        var radius = Math.Round(RadiusSlider.Value);

        Color? tint = TintPicker.Value switch
        {
            "sky" => Color.FromArgb(0x73, 0x2E, 0x9B, 0xFF),
            "rose" => Color.FromArgb(0x73, 0xFF, 0x4F, 0x8B),
            "mint" => Color.FromArgb(0x73, 0x2F, 0xD6, 0xA8),
            "amber" => Color.FromArgb(0x73, 0xFF, 0xB0, 0x2E),
            _ => null,
        };

        Demo.Variant = variant;
        Demo.BlurAmount = blur;
        Demo.CornerRadius = new CornerRadius(radius);
        Demo.Tint = tint is { } colour ? new SolidColorBrush(colour) : null;

        BlurField.Label = $"Blur: {blur:0} px";
        RadiusField.Label = $"Corner radius: {radius:0}";

        var tintLine = tint is { } shown
            ? $"\n    Tint=\"#{shown.A:X2}{shown.R:X2}{shown.G:X2}{shown.B:X2}\""
            : string.Empty;

        Pane.Xaml =
            $"<glisse:Glass\n" +
            $"    Width=\"320\"\n" +
            $"    Height=\"184\"\n" +
            $"    Padding=\"24\"\n" +
            $"    CornerRadius=\"{radius:0}\"\n" +
            $"    Variant=\"{variant}\"\n" +
            $"    BlurAmount=\"{blur:0}\"{tintLine}>\n" +
            $"    <StackPanel VerticalAlignment=\"Bottom\">\n" +
            $"        <TextBlock Text=\"Glass\" />\n" +
            $"        <TextBlock Text=\"Frosted, tinted and lit along its rim\" />\n" +
            $"    </StackPanel>\n" +
            $"</glisse:Glass>";
    }

    private void ApplyLens()
    {
        if (!_ready)
        {
            return;
        }

        var zoom = Math.Round(ZoomSlider.Value, 1);
        var size = Math.Round(LensSizeSlider.Value);

        LensGlass.Zoom = zoom;
        LensGlass.Width = size;
        LensGlass.Height = size;
        LensGlass.CornerRadius = new CornerRadius(size / 2);

        ZoomField.Label = $"Zoom: {zoom:0.0}x";
        LensSizeField.Label = $"Size: {size:0} px";

        PlaceLens(Canvas.GetLeft(LensGlass), Canvas.GetTop(LensGlass));

        Lens.Xaml =
            $"<!-- The picture behind is marked as what a lens looks at.\n     xmlns:material=\"using:Glisse\" -->\n" +
            $"<Image Source=\"...\" material:GlassBackdrop.IsSource=\"True\" />\n\n" +
            $"<glisse:Glass\n" +
            $"    Width=\"{size:0}\"\n" +
            $"    Height=\"{size:0}\"\n" +
            $"    CornerRadius=\"{size / 2:0}\"\n" +
            $"    Variant=\"Clear\"\n" +
            $"    BlurAmount=\"0\"\n" +
            $"    Zoom=\"{zoom:0.0}\"\n" +
            $"    IsInteractive=\"True\" />";
    }

    private void OnLensPressed(object sender, PointerRoutedEventArgs args)
    {
        _dragging = true;
        _grip = args.GetCurrentPoint(LensGlass).Position;
        LensGlass.CapturePointer(args.Pointer);
    }

    private void OnLensMoved(object sender, PointerRoutedEventArgs args)
    {
        if (!_dragging)
        {
            return;
        }

        var at = args.GetCurrentPoint(Field).Position;
        PlaceLens(at.X - _grip.X, at.Y - _grip.Y);
    }

    private void OnLensReleased(object sender, PointerRoutedEventArgs args)
    {
        _dragging = false;
    }

    /// <summary>
    /// Moves the lens by layout, not by a transform: the lens re-aims at the
    /// picture after a layout pass, and a render transform does not cause one.
    /// </summary>
    private void PlaceLens(double left, double top)
    {
        var maxLeft = Math.Max(0, Field.ActualWidth - LensGlass.Width);
        var maxTop = Math.Max(0, Field.ActualHeight - LensGlass.Height);

        if (Field.ActualWidth <= 0)
        {
            return;
        }

        Canvas.SetLeft(LensGlass, Math.Clamp(left, 0, maxLeft));
        Canvas.SetTop(LensGlass, Math.Clamp(top, 0, maxTop));
    }
}
