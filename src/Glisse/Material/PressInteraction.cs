using System;
using System.Numerics;
using Microsoft.UI.Composition;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;

namespace Glisse;

/// <summary>
/// Gives a piece of glass its physics: it grows under a press, then stretches
/// along a drag and squashes across it, and follows the pointer a little.
/// </summary>
/// <remarks>
/// <para>
/// This is the whole of Glisse's "stretch and squash" behaviour, which the web
/// library reaches through <c>--lg-press-stretch</c> and applies to Button,
/// Toolbar, Stepper, interactive Glass and a menu's card. Set
/// <see cref="Stretch"/> to <see cref="PressStretch.None"/> and pressed glass
/// keeps its shape and its place - it still lights up and grows.
/// </para>
/// <para>
/// Everything runs on the compositor, off the UI thread, so a drag stays smooth
/// while the app is busy. Under reduced motion the springs are skipped and
/// values are set outright.
/// </para>
/// </remarks>
internal sealed class PressInteraction : IDisposable
{
    /// <summary>How much the glass grows when pressed.</summary>
    private const float PressScale = 1.035f;

    /// <summary>How far a drag may stretch the glass, as a share of its size.</summary>
    private const float MaxStretch = 0.11f;

    /// <summary>How far the glass slides toward the pointer, as a share of the drag.</summary>
    private const float Follow = 0.16f;

    /// <summary>A drag shorter than this is a press, not a drag.</summary>
    private const float DragDeadZone = 2.5f;

    private readonly FrameworkElement _target;
    private readonly GlassLayer? _material;
    private readonly double _restBlur;

    private Visual? _visual;
    private bool _pressed;
    private Point _origin;
    private bool _disposed;

    internal PressInteraction(FrameworkElement target, GlassLayer? material = null)
    {
        _target = target;
        _material = material;
        _restBlur = material?.BlurAmount ?? 0d;

        _target.PointerPressed += OnPointerPressed;
        _target.PointerMoved += OnPointerMoved;
        _target.PointerReleased += OnPointerReleased;
        _target.PointerCanceled += OnPointerLost;
        _target.PointerCaptureLost += OnPointerLost;
        _target.PointerExited += OnPointerLost;
    }

    /// <summary>
    /// Whether a drag deforms the glass. Mirrors <c>--lg-press-stretch</c>; it
    /// has two values and no in-between.
    /// </summary>
    internal PressStretch Stretch { get; set; } = PressStretch.Normal;

    /// <summary>Set false while the control is disabled or loading.</summary>
    internal bool IsEnabled { get; set; } = true;

    private Visual Visual
    {
        get
        {
            if (_visual is null)
            {
                _visual = ElementCompositionPreview.GetElementVisual(_target);

                // Grow about the centre, not the top-left corner. Bound as an
                // expression so it stays right through every resize.
                var compositor = _visual.Compositor;
                var centre = compositor.CreateExpressionAnimation(
                    "Vector3(this.Target.Size.X / 2, this.Target.Size.Y / 2, 0)");
                _visual.StartAnimation("CenterPoint", centre);
            }

            return _visual;
        }
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs args)
    {
        if (!IsEnabled)
        {
            return;
        }

        _pressed = true;
        _origin = args.GetCurrentPoint(_target).Position;

        ApplyScale(new Vector3(PressScale, PressScale, 1f), Springs.PressDamping, Springs.PressPeriod);

        // Pressed glass thickens: the frost deepens as the material compresses.
        _material?.AnimateBlur(
            (float)(_restBlur * 1.45d),
            Springs.PressDamping,
            Springs.PressPeriod);
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs args)
    {
        if (!_pressed || !IsEnabled || Stretch == PressStretch.None)
        {
            return;
        }

        var position = args.GetCurrentPoint(_target).Position;
        var dx = (float)(position.X - _origin.X);
        var dy = (float)(position.Y - _origin.Y);

        if (MathF.Sqrt((dx * dx) + (dy * dy)) < DragDeadZone)
        {
            return;
        }

        var width = MathF.Max(1f, (float)_target.ActualWidth);
        var height = MathF.Max(1f, (float)_target.ActualHeight);

        // Normalise the drag against the surface, so a small control is not
        // flung further than a large one by the same movement.
        var nx = Math.Clamp(dx / width, -1f, 1f);
        var ny = Math.Clamp(dy / height, -1f, 1f);

        // Stretch along the drag, squash across it - volume roughly preserved,
        // which is what makes it read as a liquid rather than a rubber sheet.
        var stretchX = MathF.Abs(nx) * MaxStretch;
        var stretchY = MathF.Abs(ny) * MaxStretch;

        var scale = new Vector3(
            PressScale + stretchX - (stretchY * 0.6f),
            PressScale + stretchY - (stretchX * 0.6f),
            1f);

        ApplyScale(scale, Springs.PressDamping, Springs.PressPeriod);
        ApplyOffset(new Vector3(dx * Follow, dy * Follow, 0f), Springs.PressDamping, Springs.PressPeriod);
    }

    private void OnPointerReleased(object sender, PointerRoutedEventArgs args)
    {
        Settle();
    }

    private void OnPointerLost(object sender, PointerRoutedEventArgs args)
    {
        Settle();
    }

    /// <summary>Springs back to rest, with the slight overshoot of real glass.</summary>
    internal void Settle()
    {
        if (!_pressed)
        {
            return;
        }

        _pressed = false;

        ApplyScale(Vector3.One, Springs.ReleaseDamping, Springs.ReleasePeriod);
        ApplyOffset(Vector3.Zero, Springs.ReleaseDamping, Springs.ReleasePeriod);
        _material?.AnimateBlur((float)_restBlur, Springs.ReleaseDamping, Springs.ReleasePeriod);
    }

    private void ApplyScale(Vector3 value, float damping, TimeSpan period)
    {
        if (!SystemPreferences.AnimationsEnabled)
        {
            Visual.Scale = value;
            return;
        }

        Visual.StartAnimation("Scale", Springs.Vector3(Visual.Compositor, value, damping, period));
    }

    private void ApplyOffset(Vector3 value, float damping, TimeSpan period)
    {
        // Translation rather than Offset: Offset is owned by XAML layout, and
        // writing it fights the arrange pass. It is an implicit composition
        // property, so it is reached through the property set, not a member.
        ElementCompositionPreview.SetIsTranslationEnabled(_target, true);

        if (!SystemPreferences.AnimationsEnabled)
        {
            Visual.Properties.InsertVector3("Translation", value);
            return;
        }

        Visual.StartAnimation("Translation", Springs.Vector3(Visual.Compositor, value, damping, period));
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        _target.PointerPressed -= OnPointerPressed;
        _target.PointerMoved -= OnPointerMoved;
        _target.PointerReleased -= OnPointerReleased;
        _target.PointerCanceled -= OnPointerLost;
        _target.PointerCaptureLost -= OnPointerLost;
        _target.PointerExited -= OnPointerLost;
    }
}
