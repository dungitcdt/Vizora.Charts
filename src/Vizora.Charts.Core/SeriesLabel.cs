using System;
using System.ComponentModel;

namespace Vizora.Charts;

/// <summary>RGB colors for one data label. Null components retain the series defaults.</summary>
public readonly struct SeriesLabelStyle
{
    public int? TextColor
    {
        get;
    }
    public int? BackgroundColor
    {
        get;
    }

    public SeriesLabelStyle(int? textColor = null, int? backgroundColor = null)
    {
        TextColor = textColor;
        BackgroundColor = backgroundColor;
    }
}

public readonly struct SeriesLabelContext
{
    public SeriesBase Series
    {
        get;
    }
    public ChartPoint Point
    {
        get;
    }
    public string Text
    {
        get;
    }
    public int DefaultTextColor
    {
        get;
    }
    public int? DefaultBackgroundColor
    {
        get;
    }

    internal SeriesLabelContext(SeriesBase series, ChartPoint point, string text, int color, int? background)
    {
        Series = series;
        Point = point;
        Text = text;
        DefaultTextColor = color;
        DefaultBackgroundColor = background;
    }
}

public abstract partial class SeriesBase
{
    private Func<SeriesLabelContext, SeriesLabelStyle?>? labelStyleProvider;

    /// <summary>Styles visible data labels. Return null to use the default appearance.</summary>
    [Browsable(false)]
    public Func<SeriesLabelContext, SeriesLabelStyle?>? LabelStyleProvider
    {
        get => labelStyleProvider;
        set => Set(ref labelStyleProvider, value);
    }

    protected internal void DrawLabel(IChartCanvas canvas, ChartPoint point, string text,
        double x, double y, double size, int color, bool bold = false, int? background = null, double angle = 0)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        var style = LabelStyleProvider?.Invoke(new SeriesLabelContext(this, point, text, color, background));
        var ink = style?.TextColor ?? color;
        if ((style?.BackgroundColor ?? background) is int fill && text.Length > 0)
        {
            var width = canvas.Measure(text, size, bold);
            var padding = DataLabel.Padding;
            var radius = DataLabel.CornerRadius;
            if (canvas is MotionScene scene)
            {
                scene.LabelBackground(x, y, width, size, fill, angle, padding, radius);
            }
            else
            {
                PaintLabelBackground(canvas, x, y, width, size, fill, angle, padding, radius);
            }
        }

        if (angle != 0 && canvas is IRotatedTextCanvas rotated)
        {
            rotated.RotatedText(text, x, y, angle, size, ink, bold);
        }
        else
        {
            canvas.Text(text, x, y, size, ink, bold);
        }
    }

    internal static void PaintLabelBackground(IChartCanvas canvas, double x, double y, double width,
        double size, int color, double angle, double padding, double radius)
    {
        var halfHeight = size * .7;
        if (angle != 0 && canvas is IRotatedTextCanvas && canvas is IPolygonCanvas polygon)
        {
            // Rotated labels are anchored at the middle of the leading edge.
            var radians = angle * Math.PI / 180;
            var cos = Math.Cos(radians);
            var sin = Math.Sin(radians);
            (double X, double Y) Rotate(double dx, double dy)
            {
                return (x + dx * cos - dy * sin, y + dx * sin + dy * cos);
            }

            polygon.FillPolygon(new[]
            {
                Rotate(-padding, -halfHeight),
                Rotate(width + padding, -halfHeight),
                Rotate(width + padding, halfHeight),
                Rotate(-padding, halfHeight)
            }, color, 255);
        }
        else
        {
            canvas.Fill(x - padding, y, width + 2 * padding, 2 * halfHeight, radius, color);
        }
    }
}