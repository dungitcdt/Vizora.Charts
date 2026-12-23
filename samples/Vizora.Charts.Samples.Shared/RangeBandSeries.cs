using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts.Samples;

/// <summary>Groups observations at each X into an envelope, ordered by their projected positions.</summary>
public class RangeBandSeries : SeriesBase
{
    private byte opacity = 56;
    public byte FillOpacity
    {
        get => opacity; set => Set(ref opacity, value);
    }

    // A run contains no missing samples. Both drawing and hit testing consume the same vertices.
    private readonly struct Slice
    {
        public readonly double X, Top, Bottom;
        public readonly string Tooltip;

        public Slice(double x, double top, double bottom, string tooltip)
        {
            X = x;
            Top = top;
            Bottom = bottom;
            Tooltip = tooltip;
        }
    }

    public override void Draw(SeriesContext context)
    {
        if (context.Canvas is not IPolygonCanvas canvas)
        {
            throw new NotSupportedException("RangeBandSeries requires IPolygonCanvas.");
        }

        var run = new List<Slice>();
        foreach (var group in Items.GroupBy(p => (p.Category, p.X)).OrderBy(g => context.X(g.First())))
        {
            var point = group.First();
            var min = double.PositiveInfinity;
            var max = double.NegativeInfinity;
            foreach (var sample in group)
            {
                if (!sample.Y.HasValue)
                {
                    continue;
                }

                min = Math.Min(min, sample.Y.Value);
                max = Math.Max(max, sample.Y.Value);
            }
            if (min > max)
            {
                DrawRun(canvas, context, run);
                run.Clear();
                continue;
            }
            var text = $"{context.FormatLabel(point)}  ·  {context.SeriesName}   " +
                $"{context.FormatValue(min)} – {context.FormatValue(max)}";
            var x = context.X(point);
            var top = context.Y(max);
            var bottom = context.Y(min);
            run.Add(new Slice(x, top, bottom, text));
            context.RegisterPoint(group.First(p => p.Y == max),
                new BarGeometry(x - 2, (top + bottom) / 2 - 2, 4, 4), text);
        }
        DrawRun(canvas, context, run);
    }

    private void DrawRun(IPolygonCanvas canvas, SeriesContext context, List<Slice> run)
    {
        if (run.Count == 0)
        {
            return;
        }

        if (run.Count == 1)
        {
            var only = run[0];
            var bounds = new BarGeometry(only.X - 3, only.Top - 3, 6, only.Bottom - only.Top + 6, 3);
            canvas.Fill(bounds.X, bounds.Y, bounds.Width, bounds.Height, bounds.Radius, context.Color);
            context.RegisterRegion((x, y) => bounds.Contains(x, y) ? only.Tooltip : null);
            return;
        }

        var slices = run.ToArray();
        var polygon = new (double X, double Y)[2 * slices.Length];
        for (var i = 0; i < slices.Length; i++)
        {
            var s = slices[i];
            polygon[i] = (s.X, s.Top);
            polygon[polygon.Length - 1 - i] = (s.X, s.Bottom);
        }
        canvas.FillPolygon(polygon, context.Color, FillOpacity);
        for (var i = 1; i < slices.Length; i++)
        {
            var a = slices[i - 1];
            var b = slices[i];
            canvas.Line(a.X, a.Top, b.X, b.Top, context.Color, 1.5);
            canvas.Line(a.X, a.Bottom, b.X, b.Bottom, context.Color, 1.5);
        }
        context.RegisterRegion((x, y) => HitTest(slices, x, y));
    }

    private static string? HitTest(Slice[] slices, double x, double y)
    {
        var left = 0;
        var right = slices.Length - 1;
        if (x < slices[left].X || x > slices[right].X)
        {
            return null;
        }

        while (right - left > 1)
        {
            var middle = left + (right - left) / 2;
            if (slices[middle].X <= x)
            {
                left = middle;
            }
            else
            {
                right = middle;
            }
        }
        var a = slices[left];
        var b = slices[right];
        var t = b.X == a.X ? 0 : (x - a.X) / (b.X - a.X);
        var top = a.Top + (b.Top - a.Top) * t;
        var bottom = a.Bottom + (b.Bottom - a.Bottom) * t;
        // Keep a collapsed band (min == max) selectable.
        var tolerance = Math.Max(0, (4 - (bottom - top)) / 2);
        if (y < top - tolerance || y > bottom + tolerance)
        {
            return null;
        }

        return t <= .5 ? a.Tooltip : b.Tooltip;
    }
}
