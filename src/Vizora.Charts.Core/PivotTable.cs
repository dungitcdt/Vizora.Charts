using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public enum PivotAggregation
{
    Sum,
    Average,
    Min,
    Max,
    Count
}

internal static class PivotTable
{
    internal static bool Supports(SeriesBase series)
        => series is ColumnSeries or LineSeries or RadarSeries or ScatterSeries;

    private sealed class Cell
    {
        internal int Count;
        internal double Value;

        internal void Add(double value, PivotAggregation aggregation, ChartLocalization localization)
        {
            Count++;
            Value = aggregation switch
            {
                PivotAggregation.Count => Count,
                PivotAggregation.Min => Count == 1 ? value : Math.Min(Value, value),
                PivotAggregation.Max => Count == 1 ? value : Math.Max(Value, value),
                PivotAggregation.Average => Value * ((Count - 1d) / Count) + value / Count,
                _ => Value + value
            };
            if (double.IsInfinity(Value) || double.IsNaN(Value))
            {
                throw new FormatException(localization[ChartTextKey.PivotOverflow]);
            }
        }
    }

    internal static ChartPoint[] Build(SeriesBase series, object[] rows, BindingReader reader)
    {
        if (!Supports(series) || series.PointSelector != null || series is IRangeSeries { LowMember.Length: > 0 })
        {
            throw new FormatException(reader.Localization[ChartTextKey.PivotFields]);
        }
        if (series.XMember.Length == 0 || series.YMember.Length == 0)
        {
            throw new FormatException(reader.Localization[ChartTextKey.PivotMembers]);
        }

        var groups = new List<string>();
        var lookup = new Dictionary<string, Dictionary<(string?, double), Cell>>(StringComparer.Ordinal);
        var axes = new List<ChartPoint>();
        var seen = new HashSet<(string?, double)>();
        for (var i = 0; i < rows.Length; i++)
        {
            try
            {
                var point = reader.Read(series, rows[i], i);
                var group = Convert.ToString(reader.Field(rows[i], series.PivotMember))?.Trim();
                if (string.IsNullOrEmpty(group))
                {
                    throw new FormatException(reader.Localization.Format(ChartTextKey.MissingValue, series.PivotMember));
                }
                if (axes.Count > 0 && axes[0].Kind != point.Kind)
                {
                    throw new FormatException(reader.Localization[ChartTextKey.XType]);
                }
                if (!lookup.TryGetValue(group!, out var cells))
                {
                    groups.Add(group!);
                    lookup.Add(group!, cells = new Dictionary<(string?, double), Cell>());
                }

                var key = (point.Category, point.X);
                if (seen.Add(key))
                {
                    axes.Add(point);
                }
                if (point.Y.HasValue || series.PivotAggregation == PivotAggregation.Count)
                {
                    if (!cells.TryGetValue(key, out var cell))
                    {
                        cells.Add(key, cell = new Cell());
                    }
                    if (point.Y is double value)
                    {
                        cell.Add(value, series.PivotAggregation, reader.Localization);
                    }
                }
            }
            catch (Exception e) when (e is ArgumentException or InvalidCastException or FormatException
                or OverflowException or System.Reflection.TargetInvocationException)
            {
                throw new FormatException(reader.Localization.Format(ChartTextKey.RowError, i + 1, e.GetBaseException().Message), e);
            }
        }

        // Align all series on the same X domain, including gaps for absent cells.
        if (axes.Count > 0 && axes[0].Kind != AxisKind.Category)
        {
            axes.Sort((a, b) => a.X.CompareTo(b.X));
        }
        if ((long)groups.Count * axes.Count > 1000000)
        {
            throw new FormatException(reader.Localization[ChartTextKey.PivotLimit]);
        }
        var output = new ChartPoint[groups.Count * axes.Count];
        var index = 0;
        foreach (var group in groups)
        {
            var cells = lookup[group];
            foreach (var axis in axes)
            {
                double? value = cells.TryGetValue((axis.Category, axis.X), out var cell)
                    ? cell.Value : series.PivotMissingAsZero ? 0 : null;
                var point = axis.Kind switch
                {
                    AxisKind.Category => new ChartPoint(axis.Category!, value),
                    AxisKind.DateTime => new ChartPoint(axis.Date, value),
                    _ => new ChartPoint(axis.X, value)
                };
                output[index++] = new ChartPoint(point, group);
            }
        }
        return output;
    }
}

public sealed partial class ChartModel
{
    private System.Collections.ObjectModel.ReadOnlyCollection<SeriesBase>? displaySeries;

    // Keep the editable templates in Series. Renderer and legend share the same projected instances.
    private System.Collections.ObjectModel.ReadOnlyCollection<SeriesBase> Projection
        => displaySeries ??= ExpandSeries().AsReadOnly();

    public IReadOnlyList<SeriesBase> DisplaySeries => Projection;

    internal IList<SeriesBase> RenderSeries => visibleSeries ??= hiddenSeries.Count == 0 && levels.Count == 0
        ? Projection : CurrentSeries.Where(IsSeriesVisible).ToList();

    private List<SeriesBase> ExpandSeries()
    {
        var output = new List<SeriesBase>();
        foreach (var template in Series)
        {
            if (template.PivotMember.Length == 0)
            {
                output.Add(template);
                continue;
            }

            var first = true;
            foreach (var group in template.Items.Where(p => p.PivotKey != null).GroupBy(p => p.PivotKey))
            {
                var projected = (SeriesBase)template.CopyForDesign();
                if (!first)
                {
                    projected.Color = null;
                }
                first = false;
                projected.PivotSource = template;
                projected.Name = Series.Count == 1 || string.IsNullOrWhiteSpace(template.Name)
                    ? group.Key! : $"{template.Name} · {group.Key}";
                projected.Items = group.ToArray();
                output.Add(projected);
            }
        }
        return output;
    }
}
