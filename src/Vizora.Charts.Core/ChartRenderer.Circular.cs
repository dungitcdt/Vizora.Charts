using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

// Retained renderers can move the original slice and its label as a unit.
internal interface IPieLayerCanvas
{
    void BeginSlice(int index);
    void EndSlice();
    void PushOut(int index, double dx, double dy);
}

public sealed partial class ChartRenderer
{
    private readonly List<(SliceGeometry Shape, SliceInfo Info, BarGeometry? Row)> slices = new();
    private CircularSeries? selectedSeries;
    private CircularSeries? currentSeries;
    private double pushOut;
    public SliceInfo? SelectedSlice
    {
        get; private set;
    }
    public event EventHandler? SelectionChanged;

    public SliceInfo? SliceAt(double x, double y)
    {
        foreach (var item in slices)
        {
            if (ContainsSlice(item.Shape, item.Info, x, y) || item.Row?.Contains(x, y) == true)
            {
                return item.Info;
            }
        }

        return null;
    }

    public bool SelectSliceAt(double x, double y)
    {
        var slice = SliceAt(x, y);
        if (slice == null)
        {
            return false;
        }

        if (SelectedSlice?.Index == slice.Index)
        {
            return ClearSelection();
        }

        selectedSeries = currentSeries;
        SelectedSlice = slice;
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool ClearSelection()
    {
        if (SelectedSlice == null && SelectedPoint == null)
        {
            return false;
        }

        SelectedPoint = null;
        SelectedSlice = null;
        selectedSeries = null;
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void ResetInteraction() => ResetInteraction(false);

    private void ResetInteraction(bool keepLevel)
    {
        ResetHover();
        treeBack = null;
        if (!keepLevel)
        {
            treeSeries = null;
            treePath = "";
        }

        SetView(1, 0, 0);
        plot = default;
        cachedModel = null;
        domainCache = null;
        tablePage = 0;
        TableNext = null;
        upButton = null;
        legendRows.Clear();
        groups.Clear();
        CancelDrag();
        hits.Clear();
        slices.Clear();
        currentSeries = null;
        ClearSelection();
    }

    private void DrawCircular(ICircularCanvas canvas, ChartModel model, CircularSeries series, double width, double height)
    {
        currentSeries = series;
        pushOut = 0;
        var top = 12d;
        if (!string.IsNullOrWhiteSpace(model.Title))
        {
            canvas.Text(Fit(canvas, model.Title, width - 32, 19, true), 16, top, 19, Ink, true);
            top = 52;
        }

        if (series is GaugeSeries gauge)
        {
            DrawGauge(canvas, model, gauge, new BarGeometry(0, top, width, height - top - 12), Empty);
            return;
        }

        var indexes = new List<int>();
        var total = 0d;
        for (var i = 0; i < series.Items.Count; i++)
        {
            var value = series.Items[i].Y;
            if (value < 0)
            {
                Empty(model.Localization.Format(ChartTextKey.NegativeValue, Name(series, 0)));
                return;
            }

            if (!value.HasValue || value == 0)
            {
                continue;
            }

            indexes.Add(i);
            total += value.Value;
        }

        if (total == 0)
        {
            Empty(model.Localization[ChartTextKey.NoData]);
            return;
        }

        if (double.IsInfinity(total))
        {
            Empty(model.Localization[ChartTextKey.TotalOverflow]);
            return;
        }

        var infos = new List<SliceInfo>();
        foreach (var index in indexes)
        {
            var point = series.Items[index];
            var value = point.Y!.Value;
            var percent = value / total * 100;
            var pct = series.PercentageFormatter?.Invoke(percent) ?? (percent < .05 ? "<0.1%" : $"{percent:0.#}%");
            var info = new SliceInfo(index, point, Label(point), percent, series.GetPointColor(point, series.GetSliceColor(index, point)), Value(value), pct);
            if (SelectedSlice?.Index == index)
            {
                if (SelectedSlice.Tooltip == info.Tooltip && SelectedSlice.Color == info.Color &&
                    SelectedSlice.Percentage == info.Percentage)
                {
                    info = SelectedSlice;
                }
                else
                {
                    SelectedSlice = info;
                }
            }
            infos.Add(info);
        }
        var area = new BarGeometry(0, top, width, height - top - 12);
        var legend = model.Legend;
        var layout = legend.Position == LegendPosition.Auto
            ? legend.ArrangeTable(model.Localization, canvas, theme, area, infos, SelectedSlice, series.Name, Value(total))
            : legend.Arrange(canvas, theme, area, infos.Select(s =>
                new LegendItem(s.Label, s.Color, s.Index, s == SelectedSlice)).ToArray());
        var bounds = layout.Remaining;
        var radius = Math.Min(bounds.Width, bounds.Height) / 2 - 14;
        var outside = series.ShowLabels && series.LabelPosition == PieLabelPosition.Outside;
        var labelSize = (canvas as IChartTextDefaults)?.FontSize ?? 13;

        if (outside)
        {
            var labelWidth = Math.Min(bounds.Width * .25,
                infos.Max(info => canvas.Measure(info.PercentageText, labelSize, true)));
            radius = Math.Min(bounds.Width / 2 - labelWidth - 34, bounds.Height / 2 - labelSize - 18);
        }

        var cx = bounds.X + bounds.Width / 2;
        var cy = bounds.Y + bounds.Height / 2;
        var start = series.StartAngle % 360;
        var sweep = series.SweepAngle;
        if (!outside && sweep == 180 && (Math.Abs(start) == 180 || start == 0))
        {
            var allowance = series.InnerRadiusRatio > 0 ? 36 : 14;
            radius = Math.Min(bounds.Width / 2 - 14, bounds.Height - 14 - allowance);
            cy += (start == 0 ? -1 : 1) * (radius - allowance + 14) / 2;
        }
        var explode = indexes.Count > 1 ? Math.Min(series.ExplodeDistance, radius * .45) : 0;
        radius -= explode;
        if (radius < 18)
        {
            return;
        }
        // Keep room for the selected slice (+8) as well as the hover offset.
        if (series.HoverMode == PieHoverMode.PushOut)
        {
            pushOut = Math.Min(series.PushOutDistance, Math.Min(radius * .35, radius - 18 + 6));
            radius -= Math.Max(0, pushOut - 6);
        }

        var layers = pushOut > 0 ? canvas as IPieLayerCanvas : null;
        var hole = radius * series.InnerRadiusRatio;
        (canvas as ISeriesMotionCanvas)?.Begin(series, default, start);
        var sum = 0d;
        var angle = start;
        for (var n = 0; n < indexes.Count; n++)
        {
            var info = infos[n];
            sum += info.Point.Y!.Value;
            var end = n == indexes.Count - 1 ? start + sweep : start + sum / total * sweep;
            var selected = info == SelectedSlice;
            var mid = (angle + end) * Math.PI / 360;
            var geometry = new SliceGeometry(cx + explode * Math.Cos(mid), cy + explode * Math.Sin(mid),
                hole, radius + (selected ? 8 : 0), angle, end - angle,
                canvas is IPolygonCanvas ? series.CornerRadius : 0);
            BarGeometry? row = n < layout.Rows.Count ? layout.Rows[n] : null;
            slices.Add((geometry, info, row));
            if (end > angle)
            {
                layers?.BeginSlice(info.Index);
                series.DrawSlice(canvas, geometry, info, selected);
                layers?.EndSlice();
            }

            angle = end;
        }

        (canvas as ISeriesMotionCanvas)?.End();
        for (var i = 0; i < slices.Count; i++)
        {
            var item = slices[i];
            var g = item.Shape;
            var previous = slices[(i + slices.Count - 1) % slices.Count].Shape;
            // Limit the stroke to one third of the smaller adjacent arc.
            var limit = Math.Min(previous.SweepAngle, g.SweepAngle) * radius * Math.PI / 540;
            if (series.SeparatorWidth > 0 && slices.Count > 1 && limit >= .75 && explode == 0 &&
                (i > 0 || sweep == 360))
            {
                var a = g.At(g.StartAngle, hole);
                var b = g.At(g.StartAngle, Math.Max(g.OuterRadius, previous.OuterRadius));
                canvas.Line(a.X, a.Y, b.X, b.Y, series.SeparatorColor ?? theme.Background,
                    Math.Min(series.SeparatorWidth, limit));
            }

            if (series.ShowLabels && !outside)
            {
                layers?.BeginSlice(item.Info.Index);
                DrawPercentage(canvas, series, g, item.Info);
                layers?.EndSlice();
            }
        }

        if (outside)
        {
            DrawOutsideLabels(canvas, series, bounds, radius + explode, labelSize, series.ShowLeaderLines);
        }

        if (hole > 34)
        {
            void Center(string text, double y, int size, bool bold, int color)
            {
                text = Fit(canvas, text, hole * 1.7, size, bold);
                var point = SelectedSlice?.Point ?? new ChartPoint(model.Localization[ChartTextKey.GrandTotal], total);
                series.DrawLabel(canvas, point, text, cx - canvas.Measure(text, size, bold) / 2, y, size, color, bold);
            }

            Center(SelectedSlice?.Label ?? model.Localization[ChartTextKey.GrandTotal], cy - 23, 13, false, Muted);
            Center(SelectedSlice?.ValueText ?? Value(total), cy - 5, hole > 65 ? 23 : 17, true, Ink);
        }

        layout.Paint();
        return;

        void Empty(string message)
        {
            ClearSelection();
            var text = Fit(canvas, message, width - 24, 14);
            canvas.Text(text, (width - canvas.Measure(text, 14)) / 2, (height + top) / 2 - 10, 14, Muted);
        }

        string Value(double value) => model.FormatSeriesValue(value, series);

        string Label(ChartPoint point) => model.FormatLabel(point);
    }

    private static void DrawPercentage(IChartCanvas canvas, CircularSeries series, SliceGeometry g, SliceInfo slice)
    {
        var text = slice.PercentageText;
        var r = g.InnerRadius > 0 ? (g.InnerRadius + g.OuterRadius) / 2 : g.OuterRadius * .66;
        var width = canvas.Measure(text, 13, true);
        var clearance = Math.Min(g.OuterRadius - r, r - g.InnerRadius);
        var chord = r * Math.Sin(Math.Min(180, g.SweepAngle) * Math.PI / 360);
        if (Math.Min(clearance, chord) < Math.Sqrt(width * width + 18 * 18) / 2 + 2)
        {
            return;
        }

        var center = g.At(g.StartAngle + g.SweepAngle / 2, r);
        var rgb = slice.Color;
        var brightness = .299 * ((rgb >> 16) & 255) + .587 * ((rgb >> 8) & 255) + .114 * (rgb & 255);
        series.DrawLabel(canvas, slice.Point, text, center.X - width / 2, center.Y - 9, 13, brightness > 146 ? 0x172d47 : 0xffffff, true);
    }
}
