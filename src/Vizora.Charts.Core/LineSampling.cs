using System;
using System.Collections.Generic;

namespace Vizora.Charts;

internal static class LineSampling
{
    // Keep real extrema in source order for each screen column and preserve breaks.
    public static IReadOnlyList<ChartPoint> Reduce(IReadOnlyList<ChartPoint> items, SeriesContext context)
    {
        var plot = context.Plot;
        if (items.Count <= plot.Width * 4)
        {
            return items;
        }

        var result = new List<ChartPoint>();
        var first = -1;
        var low = 0;
        var high = 0;
        var last = 0;
        var bucket = 0d;
        for (var i = 0; i < items.Count; i++)
        {
            var p = items[i];
            if (!p.Y.HasValue)
            {
                Flush();
                if (result.Count > 0 && result[result.Count - 1].Y.HasValue)
                {
                    result.Add(p);
                }

                continue;
            }

            var x = Math.Floor(Math.Max(plot.X - 1, Math.Min(plot.X + plot.Width + 1, context.X(p))));
            if (bucket != x)
            {
                Flush();
            }

            if (first < 0)
            {
                first = low = high = i;
                bucket = x;
            }

            if (p.Y < items[low].Y)
            {
                low = i;
            }

            if (p.Y > items[high].Y)
            {
                high = i;
            }

            last = i;
        }

        Flush();
        return result;

        void Flush()
        {
            if (first < 0)
            {
                return;
            }

            result.Add(items[first]);
            var a = Math.Min(low, high);
            var b = Math.Max(low, high);
            if (a > first && a < last)
            {
                result.Add(items[a]);
            }

            if (b > a && b < last)
            {
                result.Add(items[b]);
            }

            if (last > first)
            {
                result.Add(items[last]);
            }

            first = -1;
        }
    }
}