using System;
using System.Linq;

namespace Vizora.Charts;

public class ScatterSeries : SeriesBase
{
    private double radius = 5;

    public double Radius
    {
        get => radius;
        set => Set(ref radius, value > 0 && !double.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    public override double MarkerPadding => Radius;
    public override int DrawOrder => 2;

    protected virtual void DrawPoint(SeriesContext context, ChartPoint point, double r, string? tooltip)
    {
        var x = context.X(point);
        var y = context.Y(point.Y!.Value);
        var circle = new BarGeometry(x - r, y - r, 2 * r, 2 * r, r);
        context.Canvas.Fill(circle.X, circle.Y, circle.Width, circle.Height, r, GetPointColor(point, context.Color));
        context.RegisterPoint(point, circle, tooltip);
    }

    public override void Draw(SeriesContext context)
    {
        foreach (var p in Items)
        {
            if (p.Y.HasValue)
            {
                DrawPoint(context, p, Radius, null);
            }
        }
    }
}

public class BubbleSeries : ScatterSeries
{
    private Func<double, string>? sizeFormatter;

    public Func<double, string>? SizeFormatter
    {
        get => sizeFormatter;
        set => Set(ref sizeFormatter, value);
    }

    public BubbleSeries() => Radius = 24;

    public override bool UsesPointSize => true;

    public override void Draw(SeriesContext context)
    {
        var points = Items.Where(p => p.Y.HasValue && p.Size > 0).OrderByDescending(p => p.Size).ToArray();
        foreach (var p in points)
        {
            // A shared denominator keeps the area scale consistent across series.
            var r = Radius * Math.Sqrt(p.Size / context.MaximumSize);
            var size = SizeFormatter?.Invoke(p.Size) ?? context.Localization[ChartTextKey.Size] + " = " + p.Size.ToString(context.NumberFormat);
            var text = $"{context.FormatLabel(p)}  ·  {context.SeriesName}   {context.FormatValue(p.Y!.Value)}  ·  {size}";
            DrawPoint(context, p, r, text);
        }
    }
}