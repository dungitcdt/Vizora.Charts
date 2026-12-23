using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public readonly struct BarSegment
{
    public ChartPoint Point
    {
        get;
    }
    public double Start
    {
        get;
    }
    public double End
    {
        get;
    }
    internal BarSegment(ChartPoint point, double start, double end)
    {
        Point = point;
        Start = start;
        End = end;
    }
}

// A slot is one grouped bar or one stack. Stack sums are independent per X and sign.
internal sealed class BarLayout
{
    private sealed class Accumulator
    {
        public double Total, Current;
    }

    public int SlotCount
    {
        get; private set;
    }
    public int[] Slots
    {
        get;
    }
    public List<BarSegment>[] Segments
    {
        get;
    }
    public string? Error
    {
        get; private set;
    }

    public BarLayout(IList<SeriesBase> series, ChartLocalization? localization = null)
    {
        localization ??= new ChartLocalization();
        Slots = new int[series.Count];
        Segments = Enumerable.Range(0, series.Count).Select(_ => new List<BarSegment>()).ToArray();

        var groups = new Dictionary<(ValueAxis, string), int>();
        var sums = new Dictionary<(int Slot, string? Category, double X, bool Negative), Accumulator>();

        for (var i = 0; i < series.Count; i++)
        {
            var area = series[i] as AreaSeries;
            if (!series[i].UsesColumnSlot && (area == null || area.Stacking == StackMode.None))
            {
                continue;
            }
            var column = series[i] as ColumnSeries;
            if (area != null)
            {
                // Area stacks have their own accumulator per axis and never consume column width.
                Slots[i] = -1 - (int)area.Axis;
            }
            else if (column == null || column.Stacking == StackMode.None)
            {
                Slots[i] = SlotCount++;
            }
            else
            {
                var group = (column.Axis, column.StackGroup);
                if (!groups.TryGetValue(group, out var slot))
                {
                    groups[group] = slot = SlotCount++;
                }

                Slots[i] = slot;
            }
            if (series[i] is WaterfallSeries waterfall)
            {
                var error = waterfall.BuildSteps(Segments[i]);
                Error = error == null ? null : localization[error.Value];
                if (Error != null)
                {
                    return;
                }
                continue;
            }
            if (column == null && area == null)
            {
                continue;
            }
            var seen = new HashSet<(string?, double)>();
            foreach (var p in series[i].Items)
            {
                if (!p.Y.HasValue)
                {
                    continue;
                }

                if (!seen.Add((p.Category, p.X)))
                {
                    Error = localization.Format(ChartTextKey.DuplicateX, series[i].Name);
                    return;
                }
                var value = p.Y.Value;
                if (column?.Stacking == StackMode.None)
                {
                    Segments[i].Add(new BarSegment(p, p.IsRange ? p.Low!.Value : 0, value));
                    continue;
                }
                var key = (Slots[i], p.Category, p.X, value < 0);
                if (!sums.TryGetValue(key, out var sum))
                {
                    sums[key] = sum = new Accumulator();
                }

                sum.Total += Math.Abs(value);
                if (double.IsInfinity(sum.Total))
                {
                    Error = localization[ChartTextKey.TotalOverflow];
                    return;
                }
            }
        }
        for (var i = 0; i < series.Count; i++)
        {
            var stacking = series[i] switch
            {
                ColumnSeries column => column.Stacking,
                AreaSeries area => area.Stacking,
                _ => StackMode.None
            };
            if (stacking == StackMode.None)
            {
                continue;
            }
            foreach (var p in series[i].Items)
            {
                if (!p.Y.HasValue)
                {
                    continue;
                }

                var value = p.Y.Value;
                var sum = sums[(Slots[i], p.Category, p.X, value < 0)];
                var start = Project(sum.Current);
                sum.Current += value;
                Segments[i].Add(new BarSegment(p, start, Project(sum.Current)));
                continue;

                double Project(double v) => stacking == StackMode.Percent && sum.Total > 0
                    ? v / sum.Total * 100 : v;
            }
        }
    }
}
