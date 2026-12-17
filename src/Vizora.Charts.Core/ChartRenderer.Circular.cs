using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public sealed partial class ChartRenderer
{
    private readonly List<(SliceGeometry Shape, SliceInfo Info, BarGeometry? Row)> slices = new();
    private CircularSeries? selectedSeries;
    private CircularSeries? currentSeries;
    public SliceInfo? SelectedSlice { get; private set; }
    public event EventHandler? SelectionChanged;

    public SliceInfo? SliceAt(double x, double y)
    {
        foreach (var item in slices)
            if (item.Shape.Contains(x, y) || item.Row?.Contains(x, y) == true)
                return item.Info;
        return null;
    }

    public bool SelectSliceAt(double x, double y)
    {
        var slice = SliceAt(x, y);
        if (slice == null) return false;
        if (SelectedSlice?.Index == slice.Index) return ClearSelection();
        selectedSeries = currentSeries;
        SelectedSlice = slice;
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool ClearSelection()
    {
        if (SelectedSlice == null && SelectedPoint == null) return false;
        SelectedPoint = null;
        SelectedSlice = null;
        selectedSeries = null;
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void ResetInteraction()
    {
        ResetHover();
        ResetView();
        plot = default;
        cachedModel = null;
        domainCache = null;
        CancelDrag();
        hits.Clear();
        slices.Clear();
        currentSeries = null;
        ClearSelection();
    }

    private void DrawCircular(ICircularCanvas canvas, ChartModel model, CircularSeries series, double width, double height)
    {
        currentSeries = series;
        double top = 12;
        if (!string.IsNullOrWhiteSpace(model.Title))
        {
            canvas.Text(Fit(canvas, model.Title, width - 32, 19, true), 16, top, 19, Ink, true);
            top = 52;
        }

        var indexes = new List<int>();
        double total = 0;
        for (var i = 0; i < series.Items.Count; i++)
        {
            var value = series.Items[i].Y;
            if (value < 0)
            {
                Empty($"{Name(series, 0)} · Không chấp nhận giá trị âm");
                return;
            }

            if (!value.HasValue || value == 0) continue;
            indexes.Add(i);
            total += value.Value;
        }

        if (total == 0)
        {
            Empty("Chưa có dữ liệu");
            return;
        }

        if (double.IsInfinity(total))
        {
            Empty("Tổng vượt phạm vi hiển thị");
            return;
        }

        // Reserve a table on the right, or move it under the chart on portrait surfaces.
        var side = width >= 500;
        var available = height - top - 12;
        var plotWidth = side ? Math.Min(width * .55, width - 245) : width;
        var plotHeight = side ? available : Math.Max(available * .52, available - 62 - 26 * indexes.Count);
        var radius = Math.Min(plotWidth, plotHeight) / 2 - 14;
        if (radius < 18) return;
        double cx = plotWidth / 2, cy = top + plotHeight / 2;
        var hole = radius * series.InnerRadiusRatio;
        var tableX = side ? plotWidth + 8 : 12;
        var tableWidth = width - tableX - (side ? 32 : 12);
        var tableHeight = side ? available : available - plotHeight;
        var capacity = tableWidth < 178 ? 0 : Math.Max(0, (int)((tableHeight - 60) / 24));
        var visible = Math.Min(indexes.Count, capacity);
        var overflow = visible < indexes.Count;
        if (overflow && visible > 0) visible--;
        var rows = visible + (overflow ? 1 : 0);
        var rowHeight = Math.Max(24, Math.Min(42, (tableHeight - 60) / Math.Max(1, rows)));
        var tableY = top + (side ? 0 : plotHeight) + Math.Max(0, (tableHeight - rows * rowHeight - 60) / 2);
        var start = series.StartAngle % 360;
        (canvas as MotionScene)?.Begin(series, default, start);
        double sum = 0, angle = start;
        for (var n = 0; n < indexes.Count; n++)
        {
            var index = indexes[n];
            var p = series.Items[index];
            var value = p.Y!.Value;
            sum += value;
            var end = n == indexes.Count - 1 ? start + 360 : start + sum / total * 360;
            var percent = value / total * 100;
            var pct = series.PercentageFormatter?.Invoke(percent) ?? (percent < .05 ? "<0.1%" : $"{percent:0.#}%");
            var info = new SliceInfo(index, p, Label(p), percent, series.GetSliceColor(index, p), Value(value), pct);
            var selected = SelectedSlice?.Index == index;
            if (selected && SelectedSlice != null && SelectedSlice.Tooltip == info.Tooltip && SelectedSlice.Color == info.Color && SelectedSlice.Percentage == info.Percentage)
                info = SelectedSlice;
            else if (selected) SelectedSlice = info;
            var geometry = new SliceGeometry(cx, cy, hole, radius + (selected ? 8 : 0), angle, end - angle);
            BarGeometry? row = n < visible ? new BarGeometry(tableX, tableY + 29 + n * rowHeight, tableWidth, rowHeight) : null;
            slices.Add((geometry, info, row));
            if (end > angle) series.DrawSlice(canvas, geometry, info, selected);
            angle = end;
        }

        (canvas as MotionScene)?.End();
        for (var i = 0; i < slices.Count; i++)
        {
            var item = slices[i];
            var g = item.Shape;
            var previous = slices[(i + slices.Count - 1) % slices.Count].Shape;
            var separator = Math.Min(2, Math.Min(previous.SweepAngle, g.SweepAngle) * radius * Math.PI / 540);
            if (slices.Count > 1 && separator >= .75)
            {
                var a = g.At(g.StartAngle, hole);
                var b = g.At(g.StartAngle, Math.Max(g.OuterRadius, previous.OuterRadius));
                canvas.Line(a.X, a.Y, b.X, b.Y, theme.Background, separator);
            }

            if (series.ShowLabels) DrawPercentage(canvas, g, item.Info);
        }

        if (hole > 34)
        {
            void Center(string text, double y, int size, bool bold, int color)
            {
                text = Fit(canvas, text, hole * 1.7, size, bold);
                canvas.Text(text, cx - canvas.Measure(text, size, bold) / 2, y, size, color, bold);
            }

            Center(SelectedSlice?.Label ?? "Tổng cộng", cy - 23, 13, false, Muted);
            Center(SelectedSlice?.ValueText ?? Value(total), cy - 5, hole > 65 ? 23 : 17, true, Ink);
        }

        if (tableHeight >= 84 && tableWidth >= 178)
            DrawSliceTable(canvas, series, tableX, tableY, tableWidth, visible, rowHeight, Value(total));
        return;

        void Empty(string message)
        {
            ClearSelection();
            var text = Fit(canvas, message, width - 24, 14);
            canvas.Text(text, (width - canvas.Measure(text, 14)) / 2, (height + top) / 2 - 10, 14, Muted);
        }

        string Value(double value) => model.ValueFormatter?.Invoke(value) ?? value.ToString("G10");

        string Label(ChartPoint point) => model.LabelFormatter?.Invoke(point)
            ?? (point.Kind switch
            {
                AxisKind.Category => point.Category!,
                AxisKind.DateTime => point.Date.ToString("dd/MM/yyyy"),
                _ => point.X.ToString("G10")
            });
    }

    private static void DrawPercentage(IChartCanvas canvas, SliceGeometry g, SliceInfo slice)
    {
        var text = slice.PercentageText;
        var r = g.InnerRadius > 0 ? (g.InnerRadius + g.OuterRadius) / 2 : g.OuterRadius * .66;
        var width = canvas.Measure(text, 13, true);
        var clearance = Math.Min(g.OuterRadius - r, r - g.InnerRadius);
        var chord = r * Math.Sin(Math.Min(180, g.SweepAngle) * Math.PI / 360);
        if (Math.Min(clearance, chord) < Math.Sqrt(width * width + 18 * 18) / 2 + 2) return;
        var center = g.At(g.StartAngle + g.SweepAngle / 2, r);
        var rgb = slice.Color;
        var brightness = .299 * ((rgb >> 16) & 255) + .587 * ((rgb >> 8) & 255) + .114 * (rgb & 255);
        canvas.Text(text, center.X - width / 2, center.Y - 9, 13, brightness > 146 ? 0x172d47 : 0xffffff, true);
    }

    private void DrawSliceTable(IChartCanvas canvas, CircularSeries series, double x, double y,
        double width, int visible, double rowHeight, string total)
    {
        var right = x + width - 9;
        var valueRight = right - Math.Min(86, width * .26);
        var valueWidth = Math.Min(width * .32, Math.Max(48, slices.Max(s => canvas.Measure(s.Info.ValueText, 13))));
        var labelWidth = valueRight - valueWidth - x - 40;
        canvas.Text(Fit(canvas, string.IsNullOrWhiteSpace(series.Name) ? "Danh mục" : series.Name,
            labelWidth + 22, 12, true), x + 9, y + 3, 12, Muted, true);
        Right("Giá trị", valueRight, y + 2, valueWidth, true);
        Right("Tỷ lệ", right, y + 2, right - valueRight - 6, true);
        canvas.Line(x, y + 26, x + width, y + 26, theme.Grid, 1);
        foreach (var item in slices)
        {
            if (!item.Row.HasValue) continue;
            var row = item.Row.Value;
            var info = item.Info;
            var selected = SelectedSlice?.Index == info.Index;
            if (selected) canvas.Fill(row.X, row.Y, row.Width, row.Height, 5, theme.Highlight);
            var ty = row.Y + row.Height / 2 - 9;
            canvas.Fill(x + 9, ty + 4, 10, 10, 3, info.Color);
            canvas.Text(Fit(canvas, info.Label, labelWidth, 13, selected), x + 27, ty, 13, Ink, selected);
            Right(info.ValueText, valueRight, ty, valueWidth, selected);
            Right(info.PercentageText, right, ty, right - valueRight - 6, selected);
        }

        var bottom = y + 29 + visible * rowHeight;
        if (visible < slices.Count)
        {
            canvas.Text($"+ {slices.Count - visible} mục khác", x + 9, bottom + 3, 12, Muted);
            bottom += rowHeight;
        }

        canvas.Line(x, bottom + 1, x + width, bottom + 1, theme.Grid, 1);
        canvas.Text("Tổng", x + 9, bottom + 8, 13, Ink, true);
        Right(total, valueRight, bottom + 8, valueRight - x - 60, true);
        Right("100%", right, bottom + 8, right - valueRight - 6, true);
        return;

        void Right(string text, double edge, double at, double max, bool bold = false)
        {
            text = Fit(canvas, text, max, 13, bold);
            canvas.Text(text, edge - canvas.Measure(text, 13, bold), at, 13, Ink, bold);
        }
    }
}