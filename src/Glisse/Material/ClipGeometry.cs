using System.Numerics;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Geometry;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;

namespace Glisse;

/// <summary>
/// Cuts a composition visual to a rounded rectangle, so the glass has an edge
/// rather than fading out. Glisse's rule that "glass takes its shape from
/// border-radius" lands here: the shape comes from XAML's
/// <see cref="CornerRadius"/>, never from a mask or a clip path.
/// </summary>
internal static class ClipGeometry
{
    /// <summary>
    /// A clip for <paramref name="size"/> with <paramref name="radius"/>.
    /// Uniform radii take the cheap path and need no graphics device; per-corner
    /// radii (a sheet rounded only along its top, say) are built as a real path.
    /// </summary>
    internal static CompositionClip? Create(Compositor compositor, Vector2 size, CornerRadius radius)
    {
        if (size.X <= 0 || size.Y <= 0)
        {
            return null;
        }

        // A radius can never exceed half the shorter side, or the corners
        // overlap and the shape inverts.
        var limit = MathF.Min(size.X, size.Y) / 2f;
        var topLeft = Clamp(radius.TopLeft, limit);
        var topRight = Clamp(radius.TopRight, limit);
        var bottomRight = Clamp(radius.BottomRight, limit);
        var bottomLeft = Clamp(radius.BottomLeft, limit);

        var uniform = IsClose(topLeft, topRight)
            && IsClose(topRight, bottomRight)
            && IsClose(bottomRight, bottomLeft);

        if (uniform)
        {
            var geometry = compositor.CreateRoundedRectangleGeometry();
            geometry.Size = size;
            geometry.CornerRadius = new Vector2(topLeft);
            return compositor.CreateGeometricClip(geometry);
        }

        var path = PerCornerPath(size, topLeft, topRight, bottomRight, bottomLeft);
        if (path is null)
        {
            return null;
        }

        return compositor.CreateGeometricClip(compositor.CreatePathGeometry(path));
    }

    private static CompositionPath? PerCornerPath(
        Vector2 size,
        float topLeft,
        float topRight,
        float bottomRight,
        float bottomLeft)
    {
        try
        {
            var device = CanvasDevice.GetSharedDevice();
            using var builder = new CanvasPathBuilder(device);

            builder.BeginFigure(topLeft, 0);
            builder.AddLine(size.X - topRight, 0);
            AddCorner(builder, new Vector2(size.X, topRight), topRight);
            builder.AddLine(size.X, size.Y - bottomRight);
            AddCorner(builder, new Vector2(size.X - bottomRight, size.Y), bottomRight);
            builder.AddLine(bottomLeft, size.Y);
            AddCorner(builder, new Vector2(0, size.Y - bottomLeft), bottomLeft);
            builder.AddLine(0, topLeft);
            AddCorner(builder, new Vector2(topLeft, 0), topLeft);
            builder.EndFigure(CanvasFigureLoop.Closed);

            using var geometry = CanvasGeometry.CreatePath(builder);
            return new CompositionPath(geometry);
        }
        catch (Exception)
        {
            // No usable graphics device: better unclipped glass than none.
            return null;
        }
    }

    private static void AddCorner(CanvasPathBuilder builder, Vector2 to, float radius)
    {
        if (radius <= 0)
        {
            builder.AddLine(to);
            return;
        }

        builder.AddArc(to, radius, radius, 0f, CanvasSweepDirection.Clockwise, CanvasArcSize.Small);
    }

    private static float Clamp(double value, float limit) =>
        (float)Math.Clamp(value, 0d, limit);

    private static bool IsClose(float a, float b) => MathF.Abs(a - b) < 0.5f;
}
