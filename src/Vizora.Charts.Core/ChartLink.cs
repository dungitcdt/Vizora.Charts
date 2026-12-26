using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public interface IChartSelectionSource
{
    PointInfo? SelectedPoint
    {
        get;
    }
    event EventHandler? SelectionChanged;
}

// One-way master/detail link. The callback owns the projection and the empty selection policy.
public sealed class ChartLink : IDisposable
{
    private readonly IChartSelectionSource source;
    private readonly ChartModel target;
    private readonly Action<ChartModel, PointInfo?> update;
    private bool updating;
    private bool disposed;

    public ChartLink(IChartSelectionSource source, ChartModel target, Action<ChartModel, PointInfo?> update)
    {
        this.source = source ?? throw new ArgumentNullException(nameof(source));
        this.target = target ?? throw new ArgumentNullException(nameof(target));
        this.update = update ?? throw new ArgumentNullException(nameof(update));
        Refresh();
        source.SelectionChanged += Changed;
    }

    private void Changed(object? sender, EventArgs args) => Refresh();

    public void Refresh()
    {
        if (updating || disposed)
        {
            return;
        }
        updating = true;
        target.BeginUpdate();
        try
        {
            update(target, source.SelectedPoint);
        }
        finally
        {
            try
            {
                target.EndUpdate();
            }
            finally
            {
                updating = false;
            }
        }
    }

    public void Dispose()
    {
        disposed = true;
        source.SelectionChanged -= Changed;
    }
}

// Select a contiguous window without losing the original data or replacing series styles.
public sealed class ChartRangeSelector
{
    private readonly ChartModel model;
    private readonly SeriesBase[] series;
    private readonly IReadOnlyList<ChartPoint>[] data;
    public int Count => data[0].Count;
    public int Start
    {
        get; private set;
    }
    public int End
    {
        get; private set;
    }

    public ChartRangeSelector(ChartModel model)
    {
        this.model = model ?? throw new ArgumentNullException(nameof(model));
        series = model.Series.ToArray();
        data = series.Select(s => (IReadOnlyList<ChartPoint>)s.Items.ToArray()).ToArray();
        if (model.DataSource != null || series.Length == 0 || Count == 0 ||
            data.Any(row => row.Count != Count || row.Where((p, i) =>
                p.Kind != data[0][i].Kind || p.Category != data[0][i].Category || p.X != data[0][i].X).Any()))
        {
            throw new ArgumentException("Expected nonempty, aligned Items series.", nameof(model));
        }
        End = Count - 1;
    }

    public void Select(int start, int end)
    {
        if (start < 0 || end < start || end >= Count)
        {
            throw new ArgumentOutOfRangeException(nameof(start));
        }
        if (model.DataSource != null || !series.SequenceEqual(model.Series))
        {
            throw new InvalidOperationException("Recreate the selector after changing the data source or series.");
        }
        model.BeginUpdate();
        try
        {
            Start = start;
            End = end;
            for (var i = 0; i < series.Length; i++)
            {
                series[i].Items = start == 0 && end == Count - 1 ? data[i] :
                    data[i].Skip(start).Take(end - start + 1).ToArray();
            }
        }
        finally
        {
            model.EndUpdate();
        }
    }

    public void Reset() => Select(0, Count - 1);
}
