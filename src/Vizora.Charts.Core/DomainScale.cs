using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

// Maps categories in insertion order and continuous values in proportion to their distance.
internal sealed class DomainScale
{
    private readonly Dictionary<string, int> categories = new();
    private readonly Func<ChartPoint, string>? formatter;
    private readonly double start, range, gap;
    public ChartPoint[] Labels { get; }
    public bool ContinuousTicks { get; }
    public double Band { get; private set; }
    private double origin, span;

    public DomainScale(ChartPoint[] points, ChartModel model, double width)
    {
        formatter = model.LabelFormatter;

        if (points[0].Kind == AxisKind.Category)
            foreach (var point in points)
                if (!categories.ContainsKey(point.Category!))
                    categories.Add(point.Category!, categories.Count);

        var ordered = true;
        for (var i = 1; i < points.Length; i++)
            if (Key(points[i]) <= Key(points[i - 1]))
            {
                ordered = false;
                break;
            }

        Labels = ordered ? points : points.GroupBy(Key).OrderBy(g => g.Key).Select(g => g.First()).ToArray();

        if (points[0].Kind == AxisKind.Linear
            && formatter == null
            && (model.RenderSeries.All(s => s is ScatterSeries) || (points.Length > 500 && model.RenderSeries.All(s => s is LineSeries))))
        {
            var ticks = ValueScale.NiceTicks(Labels[0].X, Labels[Labels.Length - 1].X, (int)(width / 90));
            if (ticks != null)
            {
                Labels = ticks.Select(x => new ChartPoint(x, null)).ToArray();
                ContinuousTicks = true;
            }
        }

        start = Key(Labels[0]);
        range = Key(Labels[Labels.Length - 1]) - start;
        gap = Labels.Length == 1 ? 1 : Labels.Skip(1).Select((p, i) => Key(p) - Key(Labels[i])).Min();
    }

    private double Key(ChartPoint p) => p.Kind == AxisKind.Category ? categories[p.Category!] : p.X;

    public string Format(ChartPoint p) => formatter?.Invoke(p)
        ?? (p.Kind switch
        {
            AxisKind.Category => p.Category!,
            AxisKind.DateTime => p.Date.ToString(range < 1 ? "HH:mm" : "dd/MM/yyyy"),
            _ => p.X.ToString("G10")
        });

    public bool Arrange(double from, double to, double padding)
    {
        if (double.IsInfinity(range) || to - from <= 2 * padding) return false;
        Band = ContinuousTicks ? 0 : (to - from) * (gap / (range + gap));
        var inset = Math.Max(padding, Band / 2);
        origin = from + inset;
        span = to - from - 2 * inset;
        return true;
    }

    public double Position(ChartPoint p) => PositionAt(Key(p));
    internal double PositionAt(double key) => origin + (range == 0 ? 0 : (key - start) / range * span);

    public IEnumerable<ChartPoint> VisibleLabels(double offset, double zoom)
    {
        if (ContinuousTicks && zoom > 1)
        {
            var ticks = ValueScale.NiceTicks(start + range * offset / zoom,
                start + range * (offset + 1) / zoom, Labels.Length - 1);
            if (ticks != null) return ticks.Select(x => new ChartPoint(x, null));
        }

        return Labels;
    }
}