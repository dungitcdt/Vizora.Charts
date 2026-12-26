using System.Globalization;

namespace Vizora.Charts.Web;

/// <summary>A serializable drawing for the Vizora D3 module. No model, callbacks or data source are serialized.</summary>
public sealed class ChartFrame
{
    public int Width
    {
        get;
    }
    public int Height
    {
        get;
    }
    public int Background
    {
        get;
    }
    public string Title
    {
        get;
    }
    public IReadOnlyList<object> Shapes
    {
        get;
    }

    private ChartFrame(ChartModel model, int width, int height, D3Canvas canvas)
    {
        Width = width;
        Height = height;
        Background = model.Theme.Background;
        Title = model.DisplayTitle;
        Shapes = canvas.Shapes;
    }

    /// <summary>Builds a frame for an HTTP endpoint or a standalone HTML page.</summary>
    public static ChartFrame Create(ChartModel model, int width = 960, int height = 480)
    {
        return Draw(new ChartRenderer(), model, width, height);
    }

    internal static ChartFrame Draw(ChartRenderer renderer, ChartModel model, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(model);
        if (width is < 150 or > 8192)
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (height is < 110 or > 8192)
        {
            throw new ArgumentOutOfRangeException(nameof(height));
        }

        var canvas = new D3Canvas();
        renderer.Draw(canvas, model, width, height);
        return new ChartFrame(model, width, height, canvas);
    }
}

// The command list preserves paint order, including nested clipping and label backgrounds.
internal sealed class D3Canvas : ISeriesMotionCanvas, IPieLayerCanvas, IHoverCanvas, IPolygonCanvas, IChartFontCanvas, IChartTextDefaults, IRotatedTextCanvas
{
    internal List<object> Shapes { get; } = new();
    public double Opacity { get; set; } = 1;
    public string FontFamily { get; set; } = "Segoe UI";
    public bool Italic
    {
        get; set;
    }
    public double FontSize => 13;
    public bool Bold => false;

    public double? BarOrigin
    {
        get; set;
    }

    public void Begin(SeriesBase series, BarGeometry plot, double baseline)
    {
        var effect = series switch
        {
            GaugeSeries => "gauge",
            CircularSeries => "pie",
            RadarSeries => "radar",
            ScatterSeries or TreeMapSeries => "grow",
            FunnelSeries => "down",
            WaterfallSeries or CandlestickSeries => "across",
            _ when series.UsesColumnSlot => series.IsHorizontal ? "bar" : "column",
            _ => "across"
        };

        Shapes.Add(new
        {
            kind = "series",
            type = series.GetType().Name,
            effect,
            baseline,
            sweep = (series as CircularSeries)?.SweepAngle ?? 360,
            x = plot.X,
            y = plot.Y,
            width = plot.Width,
            height = plot.Height
        });
    }

    internal object? HoverOffset { get; private set; }

    public void BeginSlice(int index)
    {
        Shapes.Add(new { kind = "slice", index });
    }

    public void EndSlice()
    {
        Shapes.Add(new { kind = "end" });
    }

    public void PushOut(int index, double dx, double dy)
    {
        HoverOffset = new { index, dx, dy };
    }

    public void End()
    {
        Shapes.Add(new { kind = "endSeries" });
    }

    public double Measure(string text, double size, bool bold)
    {
        // The server has no system fonts. Approximate advances in em for layout only.
        var width = 0d;
        foreach (var c in text)
        {
            if (char.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark || char.IsLowSurrogate(c))
            {
                continue;
            }

            width += c switch
            {
                'i' or 'l' or 'I' or '.' or ',' or ' ' or ':' or '!' or '|' => .29,
                'M' or 'W' or 'm' or 'w' or '%' or '@' => .87,
                >= '\u2e80' => 1,
                _ => char.IsUpper(c) ? .68 : .56
            };
        }

        return width * size * (bold ? 1.055 : 1);
    }

    public void Text(string text, double x, double y, double size, int color, bool bold)
    {
        RotatedText(text, x, y + size * .7, 0, size, color, bold);
    }

    public void RotatedText(string text, double x, double y, double angle, double size, int color, bool bold)
    {
        Shapes.Add(new
        {
            kind = "text",
            text,
            x,
            y,
            angle,
            size,
            color,
            bold,
            font = FontFamily,
            italic = Italic,
            opacity = Opacity
        });
    }

    public void Line(double x, double y, double x2, double y2, int color, double width)
    {
        Shapes.Add(new
        {
            kind = "line",
            x,
            y,
            x2,
            y2,
            color,
            width,
            opacity = Opacity
        });
    }

    public void Fill(double x, double y, double width, double height, double radius, int color)
    {
        if (width > 0 && height > 0)
        {
            Shapes.Add(new
            {
                kind = "rect",
                x,
                y,
                width,
                height,
                radius,
                origin = BarOrigin,
                color,
                opacity = Opacity
            });
        }
    }

    public void FillSector(SliceGeometry sector, int color)
    {
        if (sector.Outline != null)
        {
            FillPolygon(sector.Outline, color, 255);
            return;
        }

        FillGauge(sector, color, 0);
    }

    public void FillGauge(SliceGeometry sector, int color, double corner)
    {
        Shapes.Add(new
        {
            kind = "arc",
            corner,
            x = sector.X,
            y = sector.Y,
            inner = sector.InnerRadius,
            outer = sector.OuterRadius,
            start = sector.StartAngle,
            sweep = sector.SweepAngle,
            color,
            opacity = Opacity
        });
    }

    public void FillPolygon(IReadOnlyList<(double X, double Y)> vertices, int color, byte opacity)
    {
        var points = vertices.Select(p => new[] { p.X, p.Y }).ToArray();
        Shapes.Add(new
        {
            kind = "polygon",
            points,
            color,
            opacity = Opacity * opacity / 255
        });
    }

    public void PushClip(double x, double y, double width, double height)
    {
        Shapes.Add(new
        {
            kind = "clip",
            x,
            y,
            width,
            height
        });
    }

    public void PopClip()
    {
        Shapes.Add(new
        {
            kind = "end"
        });
    }
}
