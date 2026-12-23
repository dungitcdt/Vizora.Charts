using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public partial class ChartLegend
{
    private bool interactive;
    public bool Interactive
    {
        get => interactive;
        set => Set(ref interactive, value);
    }
}

public sealed class DrillLevel
{
    public string Title
    {
        get;
    }
    public IReadOnlyList<SeriesBase> Series
    {
        get;
    }

    public DrillLevel(string title, params SeriesBase[] series)
    {
        Title = title;
        Series = Array.AsReadOnly(series);
    }
}

public sealed partial class ChartModel
{
    private bool sharedTooltip;
    private bool crosshair;
    private bool dataTable;
    private readonly Stack<DrillLevel> levels = new();
    private readonly HashSet<(SeriesBase, string?)> hiddenSeries = new();
    private IList<SeriesBase>? visibleSeries;

    public bool SharedTooltip
    {
        get => sharedTooltip;
        set => Set(ref sharedTooltip, value);
    }

    public bool Crosshair
    {
        get => crosshair;
        set => Set(ref crosshair, value);
    }

    public bool ShowDataTable
    {
        get => dataTable;
        set => Set(ref dataTable, value);
    }

    public Func<PointInfo, DrillLevel?>? DrillDownProvider
    {
        get; set;
    }
    public event Action<PointInfo>? DrillThrough;
    public int DrillDepth => levels.Count;
    internal string DisplayTitle => levels.Count == 0 ? Title : levels.Peek().Title;
    internal IReadOnlyList<SeriesBase> CurrentSeries => levels.Count == 0 ? Projection : levels.Peek().Series;

    private (SeriesBase, string?) Key(SeriesBase item)
    {
        return (item.PivotSource ?? item, item.PivotSource == null ? null : item.Name);
    }

    public bool IsSeriesVisible(SeriesBase series) => !hiddenSeries.Contains(Key(series));

    public bool ToggleSeries(SeriesBase series)
    {
        if (!CurrentSeries.Contains(series))
        {
            return false;
        }
        var key = Key(series);
        if (!hiddenSeries.Remove(key))
        {
            if (RenderSeries.Count <= 1)
            {
                return false;
            }
            hiddenSeries.Add(key);
        }
        Notify(false);
        return true;
    }

    public bool DrillDown(PointInfo point)
    {
        var level = DrillDownProvider?.Invoke(point);
        if (level == null || level.Series.Count == 0)
        {
            return false;
        }
        levels.Push(level);
        Notify(true);
        return true;
    }

    public bool DrillUp()
    {
        if (levels.Count == 0)
        {
            return false;
        }
        foreach (var item in levels.Pop().Series)
        {
            hiddenSeries.Remove(Key(item));
        }
        Notify(true);
        return true;
    }

    internal bool OpenDetail(PointInfo point)
    {
        if (DrillDown(point))
        {
            return true;
        }
        if (DrillThrough == null)
        {
            return false;
        }
        DrillThrough(point);
        return true;
    }
}

public abstract partial class SeriesBase
{
    internal SeriesBase? PivotSource
    {
        get; set;
    }
}

public sealed partial class ChartRenderer
{
    internal readonly List<(BarGeometry Bounds, SeriesBase Series)> legendRows = new();
    private (double X, double Y)? cursor;
    private bool cartesian;
    private bool horizontalChart;
    private readonly List<(double Position, string Text)> groups = new();
    private BarGeometry? upButton;

    public bool ActivateAt(double x, double y)
    {
        if (cachedModel == null)
        {
            return false;
        }
        if (currentSeries != null && SliceAt(x, y) is SliceInfo slice)
        {
            return cachedModel.OpenDetail(new PointInfo(currentSeries, slice.Point, slice.Tooltip));
        }
        if (!InPlot(x, y))
        {
            return false;
        }
        var hit = ResolveHit(x, y, out var text);
        return hit?.Point is ChartPoint point &&
            cachedModel.OpenDetail(new PointInfo(hit.Series, point, text ?? hit.Series.Name));
    }

    public bool ClickControl(double x, double y)
    {
        if (TableNext?.Contains(x, y) == true)
        {
            tablePage++;
            ViewChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }
        if (upButton?.Contains(x, y) == true)
        {
            return DrillUp();
        }
        foreach (var entry in legendRows)
        {
            if (entry.Bounds.Contains(x, y))
            {
                cachedModel!.ToggleSeries(entry.Series);
                return true;
            }
        }
        return false;
    }

    private void BuildGroups(Func<ChartPoint, double> position, DomainScale domain)
    {
        foreach (var group in hits.Where(h => h.Point?.Y != null)
            .GroupBy(h => (h.Point!.Value.Category, h.Point.Value.X)))
        {
            var point = group.First().Point!.Value;
            var pos = position(point);
            var rows = group.Select(h =>
            {
                var p = h.Point!.Value;
                var index = cachedModel!.CurrentSeries.IndexOfSeries(h.Series);
                var low = p.IsRange ? cachedModel.FormatSeriesValue(p.Low!.Value, h.Series) : "";
                var value = ChartModel.JoinValues(low, " – ", cachedModel.FormatSeriesValue(p.Y!.Value, h.Series));
                return value.Length == 0 ? "" : Name(h.Series, index) + "   " + value;
            }).Where(row => row.Length > 0);
            var body = string.Join(Environment.NewLine, rows);
            if (body.Length > 0)
            {
                groups.Add((pos, domain.Format(point) + Environment.NewLine + body));
            }
        }
        groups.Sort((a, b) => a.Position.CompareTo(b.Position));
    }

    private string? SharedText(double x, double y)
    {
        if (groups.Count == 0 || !plot.Contains(x, y))
        {
            return null;
        }
        var at = horizontalChart ? y : x;
        var lo = 0;
        var hi = groups.Count - 1;
        while (lo < hi)
        {
            var mid = (lo + hi) / 2;
            if (at > (groups[mid].Position + groups[mid + 1].Position) / 2)
            {
                lo = mid + 1;
            }
            else
            {
                hi = mid;
            }
        }
        return groups[lo].Text;
    }

    internal void TrackCrosshair(double x, double y)
    {
        cursor = cartesian && cachedModel?.Crosshair == true && plot.Contains(x, y) ? (x, y) : null;
    }
}

internal static class SeriesLookup
{
    internal static int IndexOfSeries(this IReadOnlyList<SeriesBase> series, SeriesBase item)
    {
        for (var i = 0; i < series.Count; i++)
        {
            if (series[i] == item)
            {
                return i;
            }
        }
        return 0;
    }
}
