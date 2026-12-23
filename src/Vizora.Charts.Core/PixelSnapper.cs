using System;
using System.ComponentModel;

namespace Vizora.Charts;

public enum PixelSnappingMode
{
    None,
    Auto,
    Always
}

public sealed partial class ChartModel
{
    private PixelSnappingMode pixelSnapping = PixelSnappingMode.Auto;

    [Category("Display"), DefaultValue(PixelSnappingMode.Auto)]
    [Description("Align edges and straight lines to physical pixels. Auto keeps moving edges smooth.")]
    public PixelSnappingMode PixelSnapping
    {
        get => pixelSnapping;
        set
        {
            if (value is < PixelSnappingMode.None or > PixelSnappingMode.Always)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            Set(ref pixelSnapping, value);
        }
    }
}

// Only raster backends opt in. Layout, hit testing and recorded geometry stay in DIP.
internal interface IPixelCanvas
{
    PixelSnapper Pixels
    {
        get;
    }
}

[Flags]
internal enum MovingEdges
{
    None = 0,
    Left = 1,
    Right = 2,
    Top = 4,
    Bottom = 8,
    All = Left | Right | Top | Bottom
}

internal sealed class PixelSnapper
{
    private readonly double sx, sy, ox, oy, bias;
    internal PixelSnappingMode Mode
    {
        get;
        set;
    } = PixelSnappingMode.Auto;
    internal MovingEdges Moving
    {
        get; set;
    }
    internal bool SmoothLines
    {
        get; set;
    }

    // ox and oy are the device-space origin. Default GDI+ samples at integer
    // coordinates, while WPF samples at pixel centers (n + 0.5).
    internal PixelSnapper(double scaleX, double scaleY, double originX = 0, double originY = 0,
        double pixelBias = 0)
    {
        sx = scaleX;
        sy = scaleY;
        ox = originX;
        oy = originY;
        bias = pixelBias;
    }

    internal static PixelSnapper? Configure(IChartCanvas canvas, ChartModel? model)
    {
        var pixels = (canvas as IPixelCanvas)?.Pixels;
        if (pixels != null)
        {
            pixels.Mode = model?.PixelSnapping ?? PixelSnappingMode.Auto;
            pixels.Moving = MovingEdges.None;
            pixels.SmoothLines = model?.RenderSeries.Count > 0 && model.RenderSeries[0] is RadarSeries;
        }
        return pixels;
    }

    private static double Nearest(double value) => Math.Floor(value + .5 + 1e-8);

    private bool Snap(MovingEdges edge) => Mode == PixelSnappingMode.Always || (Moving & edge) == 0;

    private static void Bounds(ref double position, ref double length, double scale, double origin,
        double bias, bool first, bool last)
    {
        var a = position * scale + origin;
        var b = (position + length) * scale + origin;
        var start = first ? Nearest(a) : a;
        var end = last ? Nearest(b) : b;
        if (end <= start && length > 0)
        {
            if (first && last)
            {
                // Keep a nonempty sliver visible on the side containing its midpoint.
                start = Math.Floor((a + b) * .5);
                end = start + 1;
            }
            else
            {
                // A moving edge can briefly cross the rounded baseline.
                start = a;
                end = b;
            }
        }
        position = (start - origin + bias) / scale;
        length = (end - start) / scale;
    }

    internal void Rectangle(ref double x, ref double y, ref double width, ref double height, ref double radius)
    {
        if (Mode == PixelSnappingMode.None || sx <= 0 || sy <= 0 || width <= 0 || height <= 0 ||
            (radius > 0 && width == height && radius * 2 >= width))
        {
            return;
        }
        Bounds(ref x, ref width, sx, ox, bias, Snap(MovingEdges.Left), Snap(MovingEdges.Right));
        Bounds(ref y, ref height, sy, oy, bias, Snap(MovingEdges.Top), Snap(MovingEdges.Bottom));
        radius = Math.Min(radius, Math.Min(width, height) * .5);
    }

    internal void Line(ref double x1, ref double y1, ref double x2, ref double y2, ref double width)
    {
        if (Mode == PixelSnappingMode.None || SmoothLines || !Snap(MovingEdges.All) ||
            sx <= 0 || sy <= 0 || width <= 0 || (x1 != x2 && y1 != y2))
        {
            return;
        }
        var vertical = x1 == x2;
        var scale = vertical ? sx : sy;
        var origin = vertical ? ox : oy;
        var thickness = Math.Max(1, Nearest(width * scale));
        var center = (vertical ? x1 : y1) * scale + origin;
        var snapped = (Nearest(center - thickness / 2) + thickness / 2 - origin + bias) / scale;
        width = thickness / scale;
        if (vertical)
        {
            x1 = x2 = snapped;
            Ends(ref y1, ref y2, sy, oy);
        }
        else
        {
            y1 = y2 = snapped;
            Ends(ref x1, ref x2, sx, ox);
        }
    }

    private void Ends(ref double a, ref double b, double scale, double origin)
    {
        var start = Nearest(a * scale + origin);
        var end = Nearest(b * scale + origin);
        if (start == end)
        {
            return;
        }
        a = (start - origin + bias) / scale;
        b = (end - origin + bias) / scale;
    }
}
