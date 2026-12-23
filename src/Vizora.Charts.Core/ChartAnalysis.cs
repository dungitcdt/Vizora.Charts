using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Vizora.Charts;

public static class ChartAnalysis
{
    // Bins are left-closed, except that the final bin also includes the maximum.
    public static ColumnSeries Histogram(IEnumerable<double> values, int bins = 0)
        => Histogram(values, bins, new ChartLocalization());

    public static ColumnSeries Histogram(IEnumerable<double> values, int bins, ChartLocalization localization)
    {
        if (values == null)
        {
            throw new ArgumentNullException(nameof(values));
        }
        if (bins < 0 || bins > 10000)
        {
            throw new ArgumentOutOfRangeException(nameof(bins));
        }
        var data = values.ToArray();
        if (data.Length == 0 || data.Any(v => double.IsNaN(v) || double.IsInfinity(v)))
        {
            throw new ArgumentException("Expected a nonempty sample of finite values.", nameof(values));
        }

        var min = data.Min();
        var max = data.Max();
        if (bins == 0)
        {
            bins = 1 + (int)Math.Ceiling(Math.Log(data.Length, 2));
        }
        if (min == max)
        {
            bins = 1;
        }
        double Edge(int i) => i == bins ? max : i == 0 ? min :
            double.IsInfinity(max - min) ? min * (1 - (double)i / bins) + max * ((double)i / bins) :
                min + (max - min) * ((double)i / bins);
        var edges = Enumerable.Range(0, bins + 1).Select(Edge).ToArray();
        if (bins > 1 && edges.Distinct().Count() != edges.Length)
        {
            throw new ArgumentException("Bin edges overlap at this precision. Reduce the bin count.", nameof(bins));
        }
        var counts = new int[bins];
        foreach (var value in data)
        {
            var index = Array.BinarySearch(edges, value);
            counts[Math.Min(bins - 1, index < 0 ? ~index - 1 : index)]++;
        }
        var format = edges.Select(v => v.ToString("G6", CultureInfo.CurrentCulture)).Distinct().Count() == edges.Length
            ? "G6" : "G17";
        string Label(int i) => edges[i].ToString(format, CultureInfo.CurrentCulture);
        return new ColumnSeries
        {
            Name = localization[ChartTextKey.Frequency],
            FillCategoryBand = true,
            WidthRatio = 1,
            CornerRadius = 0,
            Items = counts.Select((count, i) => new ChartPoint(min == max ? Label(i) :
                $"[{Label(i)} – {Label(i + 1)}{(i == bins - 1 ? "]" : ")")}", count)).ToArray()
        };
    }

    public static (ColumnSeries Bars, LineSeries Cumulative) Pareto(IEnumerable<ChartPoint> points)
        => Pareto(points, new ChartLocalization());

    public static (ColumnSeries Bars, LineSeries Cumulative) Pareto(IEnumerable<ChartPoint> points,
        ChartLocalization localization)
    {
        if (points == null)
        {
            throw new ArgumentNullException(nameof(points));
        }
        var data = points.ToArray();
        if (data.Any(p => string.IsNullOrWhiteSpace(p.Category) || p.Y == null || p.Y < 0 || p.IsRange))
        {
            throw new ArgumentException("Expected categories with nonnegative values.", nameof(points));
        }
        var sorted = data.GroupBy(p => p.Category!)
            .Select(group => new ChartPoint(group.Key, group.Sum(p => p.Y!.Value)))
            .OrderByDescending(p => p.Y).ToArray();
        var total = sorted.Sum(p => p.Y!.Value);
        if (!(total > 0) || double.IsInfinity(total))
        {
            throw new ArgumentException("Expected a finite positive total.", nameof(points));
        }
        var sum = 0d;
        var cumulative = new List<ChartPoint>();
        foreach (var point in sorted)
        {
            sum += point.Y!.Value;
            cumulative.Add(new ChartPoint(point.Category!, sum / total * 100));
        }
        return (new ColumnSeries { Name = localization[ChartTextKey.Count], Items = sorted },
            new LineSeries { Name = localization[ChartTextKey.Cumulative], Axis = ValueAxis.Secondary, Items = cumulative });
    }
}
