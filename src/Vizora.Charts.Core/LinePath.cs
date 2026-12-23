using System;
using System.Collections.Generic;

namespace Vizora.Charts;

internal readonly struct LineVertex
{
    internal readonly double X, Y, Base;
    internal readonly string? Label;

    internal LineVertex(double x, double y, double baseline, string? label)
    {
        X = x;
        Y = y;
        Base = baseline;
        Label = label;
    }
}

internal sealed class LinePath
{
    private readonly SeriesContext context;
    private readonly LineSeries line;
    private readonly AreaSeries? area;
    private readonly int[] pattern;
    private int part;
    private double remaining;
    internal List<LineVertex> Samples
    {
        get;
    } = new();

    internal LinePath(SeriesContext context, LineSeries line, AreaSeries? area)
    {
        this.context = context;
        this.line = line;
        this.area = area;
        pattern = line.DashStyle switch
        {
            DashStyle.Dash => new[] { 4, 2 },
            DashStyle.Dot => new[] { 1, 2 },
            DashStyle.DashDot => new[] { 4, 2, 1, 2 },
            DashStyle.DashDotDot => new[] { 4, 2, 1, 2, 1, 2 },
            _ => Array.Empty<int>()
        };
    }

    internal void Draw(List<LineVertex> run)
    {
        Samples.AddRange(run);
        if (run.Count < 2)
        {
            return;
        }

        var path = Interpolate(run, line);
        if (area != null)
        {
            var lower = context.LowerArea;
            var floor = lower != null && (lower.LineType != line.LineType || lower.Tension != line.Tension)
                ? Interpolate(run, lower) : path;
            Fill(path, floor, area.FillOpacity);
        }
        part = 0;
        remaining = 0;
        for (var i = 1; i < path.Count; i++)
        {
            Stroke(path[i - 1], path[i]);
        }
    }

    private static List<LineVertex> Interpolate(List<LineVertex> run, LineSeries line)
    {
        if (line.LineType == LineType.Straight)
        {
            return run;
        }
        var result = new List<LineVertex> { run[0] };
        for (var i = 1; i < run.Count; i++)
        {
            var a = run[i - 1];
            var b = run[i];
            var dx = b.X - a.X;
            if (line.LineType == LineType.Spline && dx != 0)
            {
                var left = run[Math.Max(0, i - 2)];
                var right = run[Math.Min(run.Count - 1, i + 1)];
                var beforeScale = a.X == left.X ? 0 : dx / (a.X - left.X);
                var afterScale = b.X == right.X ? 0 : dx / (right.X - b.X);
                var y0 = a.Y - (a.Y - left.Y) * beforeScale;
                var y1 = b.Y + (right.Y - b.Y) * afterScale;
                var base0 = a.Base - (a.Base - left.Base) * beforeScale;
                var base1 = b.Base + (right.Base - b.Base) * afterScale;
                var steps = (int)Math.Min(48, Math.Max(2, Math.Ceiling(Math.Abs(dx) / 4)));
                for (var j = 1; j < steps; j++)
                {
                    var t = (double)j / steps;
                    var y = Curve(y0, a.Y, b.Y, y1, t, line.Tension);
                    var floor = Curve(base0, a.Base, b.Base, base1, t, line.Tension);
                    result.Add(new LineVertex(a.X + t * dx, y, floor, t < .5 ? a.Label : b.Label));
                }
            }
            else if (line.LineType != LineType.Spline)
            {
                var x = line.LineType switch
                {
                    LineType.StepBefore => a.X,
                    LineType.StepAfter => b.X,
                    _ => a.X + dx / 2
                };
                if (x != a.X)
                {
                    result.Add(new LineVertex(x, a.Y, a.Base, a.Label));
                }
                if (x != b.X)
                {
                    result.Add(new LineVertex(x, b.Y, b.Base, b.Label));
                }
            }
            result.Add(b);
        }
        return result;
    }

    // Limit tangents at turning points so a monotone segment stays between its endpoints.
    private static double Curve(double before, double a, double b, double after, double t, double tension)
    {
        var delta = b - a;
        double Tangent(double adjacent)
        {
            if (!(delta * adjacent > 0))
            {
                return 0;
            }
            return (1 - tension) * 2 * delta / (1 + delta / adjacent);
        }

        var u = 1 - t;
        return a + delta * t * t * (3 - 2 * t)
            + t * u * (u * Tangent(a - before) - t * Tangent(after - b));
    }

    private void Fill(List<LineVertex> path, List<LineVertex> baseline, byte opacity)
    {
        if (opacity == 0)
        {
            return;
        }
        var variableFloor = area!.Stacking != StackMode.None || path.Exists(v => v.Base != path[0].Base);
        var polygon = new (double X, double Y)[path.Count + (variableFloor ? baseline.Count : 2)];
        if (variableFloor)
        {
            for (var i = 0; i < baseline.Count; i++)
            {
                polygon[polygon.Length - i - 1] = (baseline[i].X, baseline[i].Base);
            }
        }
        if (!variableFloor)
        {
            polygon[path.Count] = (path[path.Count - 1].X, path[0].Base);
            polygon[path.Count + 1] = (path[0].X, path[0].Base);
        }
        for (var i = 0; i < path.Count; i++)
        {
            var b = path[i];
            polygon[i] = (b.X, b.Y);
            if (i == 0 || path[i - 1].X == b.X)
            {
                continue;
            }
            var a = path[i - 1];
            context.RegisterRegion((x, y) =>
            {
                var t = (x - a.X) / (b.X - a.X);
                if (t < 0 || t > 1)
                {
                    return null;
                }
                var edge = a.Y + (b.Y - a.Y) * t;
                var floor = a.Base + (b.Base - a.Base) * t;
                if (baseline != path)
                {
                    for (var j = 1; j < baseline.Count; j++)
                    {
                        var left = baseline[j - 1];
                        var right = baseline[j];
                        if (left.X == right.X || x < Math.Min(left.X, right.X) || x > Math.Max(left.X, right.X))
                        {
                            continue;
                        }
                        floor = left.Base + (right.Base - left.Base) * ((x - left.X) / (right.X - left.X));
                        break;
                    }
                }
                if (y < Math.Min(edge, floor) || y > Math.Max(edge, floor))
                {
                    return null;
                }
                return t <= .5 ? a.Label : b.Label;
            });
        }
        ((IPolygonCanvas)context.Canvas).FillPolygon(polygon, context.Color, opacity);
    }

    private void Stroke(LineVertex a, LineVertex b)
    {
        var canvas = context.Canvas;
        if (pattern.Length == 0)
        {
            canvas.Line(a.X, a.Y, b.X, b.Y, context.Color, line.StrokeWidth);
            return;
        }

        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var length = Math.Sqrt(dx * dx + dy * dy);
        var offset = 0d;
        while (offset < length)
        {
            if (remaining <= 0)
            {
                remaining = pattern[part] * Math.Max(1, line.StrokeWidth);
            }
            var step = Math.Min(remaining, length - offset);
            if (part % 2 == 0)
            {
                var from = offset / length;
                var to = (offset + step) / length;
                canvas.Line(a.X + dx * from, a.Y + dy * from, a.X + dx * to, a.Y + dy * to,
                    context.Color, line.StrokeWidth);
            }
            offset += step;
            remaining -= step;
            if (remaining <= 0)
            {
                part = (part + 1) % pattern.Length;
            }
        }
    }
}
