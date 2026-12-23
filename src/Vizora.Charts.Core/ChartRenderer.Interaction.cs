using System;
using System.Collections.Generic;

namespace Vizora.Charts;

public sealed class PointInfo
{
    public SeriesBase Series
    {
        get;
    }
    public ChartPoint Point
    {
        get;
    }
    public string Tooltip
    {
        get;
    }

    internal PointInfo(SeriesBase series, ChartPoint point, string tooltip)
    {
        Series = series;
        Point = point;
        Tooltip = tooltip;
    }
}

public enum ChartCommand
{
    ZoomIn, ZoomOut, Reset, Previous, Next, PanLeft, PanRight, PanUp, PanDown, Clear, DrillDown, DrillUp
}

public sealed partial class ChartRenderer
{
    private sealed class Hit
    {
        public readonly SeriesBase Series;
        public readonly ChartPoint? Point;
        public readonly BarGeometry Bounds;
        public readonly Func<double, double, string?> Read;
        public Action<IHoverCanvas, double>? Highlight;
        public string? DrillPath;

        public Hit(SeriesBase series, ChartPoint? point, BarGeometry bounds, Func<double, double, string?> read)
        {
            Series = series;
            Point = point;
            Bounds = bounds;
            Read = read;
        }

        public double X => Bounds.X + Bounds.Width / 2;
        public double Y => Bounds.Y + Bounds.Height / 2;
    }

    private readonly List<Hit> hits = new();
    private BarGeometry plot;
    private bool fixedPlot;
    private double margin;
    private bool clipTop;
    private bool clipBottom;
    private double TopMargin => clipTop ? 0 : margin;
    private double BottomMargin => clipBottom ? 0 : margin;
    private double offsetX, offsetY;
    private bool dragging, moved;
    private double pressX, pressY, previousX, previousY;
    public double ZoomFactor
    {
        get;
        private set;
    } = 1;
    public PointInfo? SelectedPoint
    {
        get; private set;
    }
    public event EventHandler? ViewChanged;
    public bool CanZoom => plot.Width > 0 && !fixedPlot;
    public bool IsDragging => dragging;

    public void InvalidateModel(ChartModel? model)
    {
        if (model == null || model != cachedModel || model.Revision != revision)
        {
            var keepLevel = treeSeries?.DrillDownEnabled == true && model?.Series.Count == 1 &&
                model.Series[0] == treeSeries && (cachedModel == null || model == cachedModel);
            ResetInteraction(keepLevel);
        }
    }

    private bool InPlot(double x, double y) => plot.Width > 0
        && x >= plot.X - margin
        && x <= plot.X + plot.Width + margin
        && y >= plot.Y - TopMargin
        && y <= plot.Y + plot.Height + BottomMargin;

    private double ViewX(double x) => plot.X + (x - plot.X) * ZoomFactor - offsetX * plot.Width;

    private double ViewY(double y) => plot.Y + (y - plot.Y) * ZoomFactor - offsetY * plot.Height;

    private bool SetView(double zoom, double x, double y)
    {
        x = Math.Max(0, Math.Min(zoom - 1, x));
        y = Math.Max(0, Math.Min(zoom - 1, y));
        if (ZoomFactor == zoom && x == offsetX && y == offsetY)
        {
            return false;
        }

        ZoomFactor = zoom;
        offsetX = x;
        offsetY = y;
        hits.Clear();
        ViewChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool ZoomAt(double factor, double x, double y)
    {
        if (!CanZoom || !InPlot(x, y) || !(factor > 0) || double.IsInfinity(factor))
        {
            return false;
        }

        var zoom = Math.Max(1, Math.Min(32, ZoomFactor * factor));
        var ratio = zoom / ZoomFactor;
        return SetView(zoom, offsetX * ratio + (x - plot.X) / plot.Width * (ratio - 1),
            offsetY * ratio + (y - plot.Y) / plot.Height * (ratio - 1));
    }

    public bool Zoom(double factor) => ZoomAt(factor, plot.X + plot.Width / 2, plot.Y + plot.Height / 2);
    public bool Pan(double dx, double dy) => CanZoom && !double.IsNaN(dx) && !double.IsNaN(dy) && SetView(ZoomFactor, offsetX - dx / plot.Width, offsetY - dy / plot.Height);
    public bool ResetView() => treePath.Length > 0 ? ChangeLevel("") : SetView(1, 0, 0);

    public bool BeginDrag(double x, double y)
    {
        if (!InPlot(x, y) && treeBack?.Contains(x, y) != true)
        {
            return false;
        }

        pressX = previousX = x;
        pressY = previousY = y;
        dragging = true;
        moved = false;
        return true;
    }

    public void DragTo(double x, double y)
    {
        if (!dragging || (!moved && Math.Abs(x - pressX) + Math.Abs(y - pressY) < 4))
        {
            return;
        }

        moved = true;
        Pan(x - previousX, y - previousY);
        previousX = x;
        previousY = y;
    }

    public void EndDrag(double x, double y)
    {
        if (!dragging)
        {
            return;
        }

        DragTo(x, y);
        dragging = false;
        if (moved)
        {
            return;
        }

        if (treeBack?.Contains(pressX, pressY) == true && treeBack.Value.Contains(x, y))
        {
            DrillUp();
        }
        else if (treeSeries == null || !OpenGroup(ResolveHit(x, y, out _)?.DrillPath))
        {
            SelectPointAt(x, y);
        }
    }

    public void CancelDrag() => dragging = false;

    private bool Matches(Hit h) => SelectedPoint != null && h.Series == SelectedPoint.Series && h.Point.HasValue && h.Point.Value.Equals(SelectedPoint.Point);

    private bool Select(Hit hit, bool toggle)
    {
        if (!hit.Point.HasValue)
        {
            return false;
        }

        if (toggle && Matches(hit))
        {
            return ClearSelection();
        }

        SelectedPoint = new PointInfo(hit.Series, hit.Point.Value, hit.Read(hit.X, hit.Y) ?? hit.Series.Name);
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private Hit? ResolveHit(double x, double y, out string? text)
    {
        text = null;
        for (var i = hits.Count - 1; i >= 0; i--)
        {
            var hit = hits[i];
            text = hit.Read(x, y);
            if (text == null)
            {
                continue;
            }

            if (hit.Point.HasValue || hit.DrillPath != null)
            {
                return hit;
            }
            // Filled areas refer to the nearest registered sample.
            foreach (var candidate in hits)
            {
                if (candidate.Series == hit.Series && candidate.Point.HasValue && candidate.Read(candidate.X, candidate.Y) == text)
                {
                    return candidate;
                }
            }

            return null;
        }

        return null;
    }

    public bool SelectPointAt(double x, double y)
    {
        if (!InPlot(x, y))
        {
            return false;
        }

        var hit = ResolveHit(x, y, out var text);
        return hit != null ? Select(hit, true) : text == null && ClearSelection();
    }

    private void DrawSelection(IChartCanvas canvas)
    {
        if (SelectedPoint == null)
        {
            return;
        }

        foreach (var h in hits)
        {
            if (!Matches(h))
            {
                continue;
            }

            if (h.Series.UsesColumnSlot || h.Series is HeatMapSeries or TreeMapSeries)
            {
                var x = h.Bounds.X;
                var y = h.Bounds.Y;
                var r = x + h.Bounds.Width;
                var b = y + h.Bounds.Height;
                canvas.Line(x, y, r, y, Ink, 2);
                canvas.Line(r, y, r, b, Ink, 2);
                canvas.Line(r, b, x, b, Ink, 2);
                canvas.Line(x, b, x, y, Ink, 2);
            }
            else
            {
                canvas.Fill(h.X - 8, h.Y - 8, 16, 16, 8, Ink);
                canvas.Fill(h.X - 5, h.Y - 5, 10, 10, 5, theme.Background);
                canvas.Fill(h.X - 3, h.Y - 3, 6, 6, 3, Ink);
            }

            break;
        }
    }

    private bool Step(int direction)
    {
        if (slices.Count > 0)
        {
            var current = slices.FindIndex(s => s.Info.Index == SelectedSlice?.Index);
            if (current < 0)
            {
                current = direction > 0 ? -1 : 0;
            }

            SelectedSlice = slices[(current + direction + slices.Count) % slices.Count].Info;
            selectedSeries = currentSeries;
            SelectionChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }

        var index = hits.FindIndex(Matches);
        if (index < 0 && direction < 0)
        {
            index = 0;
        }

        for (var i = 0; i < hits.Count; i++)
        {
            index = (index + direction + hits.Count) % hits.Count;
            var h = hits[index];
            if (h.Point.HasValue && InPlot(h.X, h.Y))
            {
                return Select(h, false);
            }
        }

        return false;
    }

    public bool Execute(ChartCommand command) => command switch
    {
        ChartCommand.ZoomIn => Zoom(1.25),
        ChartCommand.ZoomOut => Zoom(.8),
        ChartCommand.Previous => Step(-1),
        ChartCommand.Next => Step(1),
        ChartCommand.PanLeft => Pan(plot.Width * .15, 0),
        ChartCommand.PanRight => Pan(-plot.Width * .15, 0),
        ChartCommand.PanUp => Pan(0, plot.Height * .15),
        ChartCommand.PanDown => Pan(0, -plot.Height * .15),
        ChartCommand.Reset => ResetView(),
        ChartCommand.Clear => ClearSelection(),
        ChartCommand.DrillDown => OpenGroup(SelectedPoint?.Point.GroupPath) ||
            (SelectedPoint != null && cachedModel?.OpenDetail(SelectedPoint) == true),
        ChartCommand.DrillUp => DrillUp(),
        _ => false
    };
}
