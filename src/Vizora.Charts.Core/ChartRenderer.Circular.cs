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

        if (series is GaugeSeries gauge)
        {
            DrawGauge(canvas, model, gauge, new BarGeometry(0, top, width, height - top - 12), Empty);
            return;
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

        var infos = new List<SliceInfo>();
        foreach (var index in indexes)
        {
            var point = series.Items[index];
            var value = point.Y!.Value;
            var percent = value / total * 100;
            var pct = series.PercentageFormatter?.Invoke(percent) ?? (percent < .05 ? "<0.1%" : $"{percent:0.#}%");
            var info = new SliceInfo(index, point, Label(point), percent, series.GetSliceColor(index, point), Value(value), pct);
            if (SelectedSlice?.Index == index)
            {
                if (SelectedSlice.Tooltip == info.Tooltip && SelectedSlice.Color == info.Color &&
                    SelectedSlice.Percentage == info.Percentage) info = SelectedSlice;
                else SelectedSlice = info;
            }
            infos.Add(info);
        }
        var area = new BarGeometry(0, top, width, height - top - 12);
        var legend = model.Legend;
        var layout = legend.Position == LegendPosition.Auto
            ? legend.ArrangeTable(canvas, theme, area, infos, SelectedSlice, series.Name, Value(total))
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

        if (radius < 18) return;
        double cx = bounds.X + bounds.Width / 2, cy = bounds.Y + bounds.Height / 2;
        var hole = radius * series.InnerRadiusRatio;
        var start = series.StartAngle % 360;
        (canvas as MotionScene)?.Begin(series, default, start);
        double sum = 0, angle = start;
        for (var n = 0; n < indexes.Count; n++)
        {
            var info = infos[n];
            sum += info.Point.Y!.Value;
            var end = n == indexes.Count - 1 ? start + 360 : start + sum / total * 360;
            var selected = info == SelectedSlice;
            var geometry = new SliceGeometry(cx, cy, hole, radius + (selected ? 8 : 0), angle, end - angle);
            BarGeometry? row = n < layout.Rows.Count ? layout.Rows[n] : null;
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

            if (series.ShowLabels && !outside)
            {
                DrawPercentage(canvas, g, item.Info);
            }
        }

        if (outside)
        {
            DrawOutsideLabels(canvas, bounds, radius, labelSize, series.ShowLeaderLines);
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

        layout.Paint();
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
}
