using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public sealed partial class ChartRenderer
{
    private void DrawRadar(IChartCanvas canvas, ChartModel model, double width, double height, Action<string> message)
    {
        if (model.RenderSeries.Any(s => s is not RadarSeries || s.Axis != ValueAxis.Primary))
        {
            message(model.Localization[ChartTextKey.RadarSeries]);
            return;
        }

        var series = model.RenderSeries.Cast<RadarSeries>().ToArray();
        var axes = new List<ChartPoint>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var values = new List<Dictionary<string, ChartPoint>>();
        var peak = 0d;
        var hasValue = false;

        foreach (var s in series)
        {
            var points = new Dictionary<string, ChartPoint>(StringComparer.Ordinal);

            foreach (var point in s.Items)
            {
                if (point.Kind != AxisKind.Category || string.IsNullOrWhiteSpace(point.Category) || points.ContainsKey(point.Category!))
                {
                    message(model.Localization[ChartTextKey.RadarNames]);
                    return;
                }

                if (point.Y < 0)
                {
                    message(model.Localization[ChartTextKey.RadarNegative]);
                    return;
                }

                if (seen.Add(point.Category!))
                {
                    axes.Add(point);
                }

                points.Add(point.Category!, point);

                if (point.Y is double value)
                {
                    peak = Math.Max(peak, value);
                    hasValue = true;
                }
            }

            values.Add(points);
        }

        if (!hasValue)
        {
            message(model.Localization[ChartTextKey.NoData]);
            return;
        }

        if (axes.Count < 3)
        {
            message(model.Localization[ChartTextKey.RadarCount]);
            return;
        }

        if (model.RadarMaximum < peak)
        {
            message(model.Localization[ChartTextKey.RadarLimit]);
            return;
        }

        var maximum = model.RadarMaximum ?? AutomaticMaximum(peak);
        var area = Header(canvas, model, width, height);
        var defaults = canvas as IChartTextDefaults;
        var size = defaults?.FontSize ?? 12;
        var bold = defaults?.Bold ?? false;

        var labels = axes.Select(p => model.LabelFormatter?.Invoke(p) ?? p.Category!).ToArray();
        var labelWidth = Math.Min(
            area.Width * .25,
            labels.Max(l => canvas.Measure(l, size, bold)));

        var radius = Math.Min(
            area.Width / 2 - labelWidth - 24,
            area.Height / 2 - size * 1.5 - 19);

        if (radius < 18)
        {
            return;
        }

        var cx = area.X + area.Width / 2;
        var cy = area.Y + area.Height / 2;
        plot = new BarGeometry(cx - radius, cy - radius, radius * 2, radius * 2);
        margin = 12;

        var directions = new (double X, double Y)[axes.Count];

        for (var i = 0; i < axes.Count; i++)
        {
            var angle = i * (2 * Math.PI / axes.Count);
            directions[i] = (Math.Sin(angle), -Math.Cos(angle));
        }

        var levels = Math.Max(1, Math.Min(5, (int)(radius * Math.Cos(Math.PI / axes.Count) / (size * 1.55))));

        for (var level = 1; level <= levels; level++)
        {
            var fraction = (double)level / levels;

            var circle = series[0].GridShape == RadarGridShape.Circle;
            var sides = circle ? Math.Max(64, (int)Math.Ceiling(radius * fraction)) : axes.Count;
            for (var i = 0; i < sides; i++)
            {
                var a = GridPoint(i);
                var b = GridPoint((i + 1) % sides);
                canvas.Line(a.X, a.Y, b.X, b.Y, level == levels ? theme.Baseline : theme.Grid, 1);
            }

            (double X, double Y) GridPoint(int index)
            {
                if (!circle)
                {
                    return At(index, fraction);
                }
                var angle = index * 2 * Math.PI / sides;
                return (cx + radius * fraction * Math.Sin(angle), cy - radius * fraction * Math.Cos(angle));
            }
        }

        for (var i = 0; i < axes.Count; i++)
        {
            var a = At(i, 1);
            canvas.Line(cx, cy, a.X, a.Y, theme.Grid, 1);
            var (dx, dy) = directions[i];
            var label = Fit(canvas, labels[i], labelWidth + 1, size, bold);
            var length = canvas.Measure(label, size, bold);
            var x = a.X + dx * 12 - (Math.Abs(dx) < .01 ? length / 2 : dx < 0 ? length : 0);
            var y = a.Y + dy * (size * .75 + 10) - size * .7;
            canvas.Text(label, x, y, size, Ink, bold);
        }

        for (var j = 0; j < series.Length; j++)
        {
            var s = series[j];
            var vertices = new (double X, double Y)?[axes.Count];

            for (var i = 0; i < axes.Count; i++)
            {
                if (!values[j].TryGetValue(axes[i].Category!, out var point) || point.Y is not double value)
                {
                    continue;
                }

                var p = At(i, value / maximum);
                vertices[i] = p;

                var bounds = new BarGeometry(p.X - 7, p.Y - 7, 14, 14, 7);
                var text = $"{labels[i]}  ·  {Name(s, model.CurrentSeries.IndexOfSeries(s))}   {model.FormatSeriesValue(value, s)}";
                hits.Add(new Hit(s, point, bounds, (x, y) => bounds.Contains(x, y) ? text : null));
            }

            (canvas as ISeriesMotionCanvas)?.Begin(s, plot, 0);
            s.DrawRadar(canvas, vertices, Color(s, model.CurrentSeries.IndexOfSeries(s)), theme);
        }

        (canvas as ISeriesMotionCanvas)?.End();
        // Put tick labels between spokes and keep the markers unobstructed.

        for (var level = 1; level <= levels; level++)
        {
            var fraction = (double)level / levels;
            var scale = series[0].GridShape == RadarGridShape.Circle ? 1 / Math.Cos(Math.PI / axes.Count) : 1;
            var a = At(0, fraction * scale);
            var b = At(axes.Count - 1, fraction * scale);
            var text = Fit(canvas, Format(maximum * fraction), radius * .6, size, bold);
            var w = canvas.Measure(text, size, bold);
            var x = (a.X + b.X - w) / 2;
            var y = (a.Y + b.Y) / 2 - size * .7;

            var bounds = new BarGeometry(x - 2, y, w + 4, size * 1.4);

            if (hits.Any(h => Math.Abs(h.X - x - w / 2) < w / 2 + 7 && Math.Abs(h.Y - y - size * .7) < size * .7 + 5))
            {
                continue;
            }

            canvas.Fill(bounds.X, bounds.Y, bounds.Width, bounds.Height, 3, theme.Background);
            canvas.Text(text, x, y, size, Muted, bold);
        }

        DrawSelection(canvas);

        (double X, double Y) At(int index, double fraction)
            => (cx + directions[index].X * radius * fraction, cy + directions[index].Y * radius * fraction);

        string Format(double value) => model.FormatAxisValue(value);
    }

    private static double AutomaticMaximum(double peak)
    {
        if (peak == 0)
        {
            return 1;
        }

        var unit = Math.Pow(10, Math.Floor(Math.Log10(peak)));

        if (unit == 0)
        {
            return peak;
        }

        var rounded = Math.Ceiling(peak / unit) * unit;
        return double.IsInfinity(rounded) ? peak : Math.Max(peak, rounded);
    }
}
