using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public sealed partial class ChartRenderer
{
    private ChartTheme theme = ChartTheme.Light;
    private int Ink => theme.Foreground;
    private int Muted => theme.Muted;
    private ChartModel? cachedModel;
    private long revision;
    private DomainScale? domainCache;
    private double cachedWidth;

    public string? HitTest(double x, double y)
    {
        if (slices.Count > 0) return SliceAt(x, y)?.Tooltip;
        if (!InPlot(x, y)) return null;

        for (var i = hits.Count - 1; i >= 0; i--)
        {
            var text = hits[i].Read(x, y);
            if (text != null) return text;
        }

        return null;
    }

    private static string Fit(IChartCanvas canvas, string text, double width, double size = 12, bool bold = false)
    {
        if (canvas.Measure(text, size, bold) <= width) return text;
        int lo = 0, hi = text.Length;
        while (hi - lo > 1)
        {
            var mid = (lo + hi) / 2;
            if (canvas.Measure(text.Substring(0, mid) + "…", size, bold) <= width) lo = mid;
            else hi = mid;
        }

        return text.Substring(0, lo) + "…";
    }

    private int Color(SeriesBase s, int i) => s.Color ?? theme.Palette[i % theme.Palette.Count];
    private static string Name(SeriesBase s, int i) => string.IsNullOrWhiteSpace(s.Name) ? $"Series {i + 1}" : s.Name;

    private double Header(IChartCanvas canvas, ChartModel model, double width)
    {
        double top = 12;
        if (!string.IsNullOrEmpty(model.Title))
        {
            canvas.Text(Fit(canvas, model.Title, width - 32, 19, true), 16, top, 19, Ink, true);
            top += 36;
        }

        double left = 16;
        for (var i = 0; i < model.Series.Count; i++)
        {
            var s = model.Series[i];
            var suffix = s.Axis == ValueAxis.Secondary ? " (phải)" : "";
            var name = Fit(canvas, Name(s, i), width - 56 - canvas.Measure(suffix, 13), 13) + suffix;
            var length = canvas.Measure(name, 13) + 40;
            if (left > 16 && left + length > width)
            {
                left = 16;
                top += 23;
            }

            canvas.Fill(left, top + 5, 10, 10, 3, Color(s, i));
            canvas.Text(name, left + 17, top, 13, Muted);
            left += length;
        }

        return top + 36;
    }

    public void Draw(IChartCanvas canvas, ChartModel? model, double width, double height)
    {
        InvalidateModel(model);
        ResetHover();
        plot = default;
        hits.Clear();
        slices.Clear();
        currentSeries = null;
        if (SelectedSlice != null
            && (model?.Series.Count != 1
                || model.Series[0] != selectedSeries
                || SelectedSlice.Index >= selectedSeries!.Items.Count
                || !selectedSeries.Items[SelectedSlice.Index].Equals(SelectedSlice.Point)))
            ClearSelection();
        if (model == null || width < 150 || height < 110) return;
        cachedModel = model;
        revision = model.Revision;
        theme = model.Theme;
        if (theme.Background != 0xffffff) canvas.Fill(0, 0, width, height, 0, theme.Background);

        var series = model.Series;
        if (series.Any(s => s is CircularSeries))
        {
            if (series.Count != 1 || series[0].Axis != ValueAxis.Primary)
            {
                ClearSelection();
                Message("Pie và Doughnut chỉ dùng một chuỗi, không ghép với trục Cartesian");
                return;
            }

            if (canvas is not ICircularCanvas circular)
                throw new NotSupportedException("Pie and Doughnut require ICircularCanvas.");
            DrawCircular(circular, model, (CircularSeries)series[0], width, height);
            return;
        }

        var all = series.SelectMany(s => s.Items.Where(p => !s.UsesPointSize || p.Size > 0)).ToArray();
        if (!all.Any(p => p.Y.HasValue))
        {
            Message("Chưa có dữ liệu");
            return;
        }

        if (all.Any(p => p.Kind != all[0].Kind))
        {
            Message("Cần cùng kiểu trục X");
            return;
        }

        var horizontal = series[0].IsHorizontal;
        var secondary = series.Any(s => s.Axis == ValueAxis.Secondary);
        if (series.Any(s => s.IsHorizontal != horizontal))
        {
            Message("Không thể ghép thanh ngang với biểu đồ đứng");
            return;
        }

        if (horizontal && secondary)
        {
            Message("Thanh ngang chỉ dùng trục chính");
            return;
        }

        if (series.GroupBy(s => s.Axis).Any(g => g.Select(s => s is ColumnSeries c && c.Stacking == StackMode.Percent).Distinct().Count() > 1))
        {
            Message("Cần tách trục cho tỷ lệ 100% và giá trị thường");
            return;
        }

        var bars = new BarLayout(series);
        if (bars.Error != null)
        {
            Message(bars.Error);
            return;
        }

        var maximumSize = series.Where(s => s.UsesPointSize).SelectMany(s => s.Items)
           .Where(p => p.Y.HasValue).Select(p => p.Size).DefaultIfEmpty(0).Max();
        if (domainCache == null || width != cachedWidth)
        {
            domainCache = new DomainScale(all, model, width);
            cachedWidth = width;
        }

        var domain = domainCache;
        var padding = series.Max(s => s.MarkerPadding);
        var top = Header(canvas, model, width) + padding;
        var bottom = height - 42 - padding;
        if (bottom - top < 20) return;

        var target = (int)(horizontal ? width / 100 : (bottom - top) / 55);
        var primary = ValueScale.Create(model, bars, ValueAxis.Primary, target);
        var other = secondary ? ValueScale.Create(model, bars, ValueAxis.Secondary, target) : null;

        if (primary == null || (secondary && other == null))
        {
            Message("Ngoài phạm vi hiển thị");
            return;
        }

        var showPrimary = series.Any(s => s.Axis == ValueAxis.Primary);
        var left = 26
            + (horizontal
                ? Math.Min(width * .33, domain.Labels.Max(p => canvas.Measure(domain.Format(p), 12)))
                : showPrimary
                    ? AxisWidth(primary)
                    : 0);
        var right = width - 22 - (other == null ? 0 : 10 + AxisWidth(other));
        if (right - left < 25) return;
        if (!domain.Arrange(horizontal ? top : left, horizontal ? bottom : right, padding)) return;

        plot = new BarGeometry(left, top, right - left, bottom - top);
        margin = Math.Max(8, padding);

        if (showPrimary) DrawScale(primary, false, true);
        if (other != null) DrawScale(other, true, !showPrimary);

        double nextLabel = 0, lastMeasurement = double.NegativeInfinity;
        foreach (var point in domain.VisibleLabels(horizontal ? offsetY : offsetX, ZoomFactor))
        {
            var pos = Position(point);
            if (pos < (horizontal ? top : left) - .01 || pos > (horizontal ? bottom : right) + .01) continue;
            if (horizontal)
            {
                if (pos < nextLabel) continue;
                var text = Fit(canvas, domain.Format(point), left - 26);
                canvas.Text(text, left - 12 - canvas.Measure(text, 12), pos - 8, 12, Muted);
                nextLabel = pos + 17;
            }
            else
            {
                if (domain.ContinuousTicks) canvas.Line(pos, top, pos, bottom, theme.Grid, 1);
                if (pos < nextLabel || pos - lastMeasurement < 6) continue;
                lastMeasurement = pos;
                var text = Fit(canvas, domain.Format(point), Math.Max(35, (right - left) / 3));
                var length = canvas.Measure(text, 12);
                var x = Math.Min(right + 16 - length, Math.Max(left - 12, pos - length / 2));
                if (x < nextLabel) continue;
                canvas.Text(text, x, bottom + padding + 13, 12, Muted);
                nextLabel = x + length + 12;
            }
        }

        var slotWidth = Math.Min(70, domain.Band * ZoomFactor * .74 / Math.Max(1, bars.SlotCount));
        var clip = canvas as IClipCanvas;
        clip?.PushClip(left - margin, top - margin, right - left + 2 * margin, bottom - top + 2 * margin);
        try
        {
            foreach (var i in Enumerable.Range(0, series.Count).OrderBy(i => series[i].DrawOrder))
            {
                var s = series[i];
                var axis = s.Axis == ValueAxis.Secondary ? other! : primary;
                (canvas as MotionScene)?.Begin(s, plot, s.UsesColumnSlot ? Project(axis, 0) : 0);
                var offset = s.UsesColumnSlot ? (bars.Slots[i] - (bars.SlotCount - 1) / 2.0) * slotWidth : 0;
                s.Draw(new SeriesContext(canvas, Color(s, i), Position, v => Project(axis, v),
                    slotWidth, offset, Name(s, i), domain.Format, axis.Format,
                    read => hits.Add(new Hit(s, null, default, read)), bars.Segments[i], maximumSize, plot, theme,
                    (p, bounds, read) => hits.Add(new Hit(s, p, bounds, read))));
            }

            (canvas as MotionScene)?.End();
            DrawSelection(canvas);
        }
        finally { clip?.PopClip(); }

        return;

        void Message(string text)
        {
            text = Fit(canvas, text, width - 12, 14);
            canvas.Text(text, (width - canvas.Measure(text, 14)) / 2, height / 2 - 10, 14, Muted);
        }

        double AxisWidth(ValueScale axis) => axis.Ticks.Max(v => canvas.Measure(axis.TickText(v), 12));
        double Position(ChartPoint p) => horizontal ? ViewY(domain.Position(p)) : ViewX(domain.Position(p));

        double Project(ValueScale scale, double v) => horizontal
            ? ViewX(left + scale.Ratio(v) * (right - left))
            : ViewY(bottom - scale.Ratio(v) * (bottom - top));

        void DrawScale(ValueScale scale, bool onRight, bool grid)
        {
            double next = 0;
            var begin = horizontal ? offsetX / ZoomFactor : 1 - (offsetY + 1) / ZoomFactor;
            var ticks = ZoomFactor == 1
                ? scale.Ticks
                : ValueScale.NiceTicks(scale.Value(begin),
                    scale.Value(begin + 1 / ZoomFactor), target)
                ?? scale.Ticks;

            foreach (var tick in ticks)
            {
                var pos = Project(scale, tick);
                if (pos < (horizontal ? left : top) - .01 || pos > (horizontal ? right : bottom) + .01) continue;

                var text = scale.TickText(tick);
                var w = canvas.Measure(text, 12);
                var line = tick == 0 ? theme.Baseline : theme.Grid;

                if (horizontal)
                {
                    canvas.Line(pos, top, pos, bottom, line, 1);
                    var x = Math.Min(width - w - 5, pos - w / 2);
                    if (x < next) continue;
                    canvas.Text(text, x, bottom + 13, 12, Muted);
                    next = x + w + 8;
                }
                else
                {
                    if (grid) canvas.Line(left, pos, right, pos, line, 1);
                    if (onRight) canvas.Line(right, pos, right + 5, pos, Muted, 1);
                    canvas.Text(text, onRight ? right + 10 : left - 12 - w, pos - 8, 12, Muted);
                }
            }
        }
    }
}