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

    internal static string Fit(IChartCanvas canvas, string text, double width, double size = 12, bool bold = false)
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

    private BarGeometry Header(IChartCanvas canvas, ChartModel model, double width, double height,
        LegendItem[]? customEntries = null)
    {
        double top = 12;
        if (!string.IsNullOrEmpty(model.Title))
        {
            canvas.Text(Fit(canvas, model.Title, width - 32, 19, true), 16, top, 19, Ink, true);
            top += 36;
        }

        var entries = new List<LegendItem>();

        for (var i = 0; i < model.RenderSeries.Count; i++)
        {
            var s = model.RenderSeries[i];
            var label = Name(s, i) + (s.Axis == ValueAxis.Secondary ? " (phải)" : "");

            if (s is WaterfallSeries waterfall)
            {
                entries.Add(new LegendItem("Tăng", waterfall.IncreaseColor, i));
                entries.Add(new LegendItem("Giảm", waterfall.DecreaseColor, i));
                entries.Add(new LegendItem("Tổng", Color(s, i), i));
            }
            else if (s is CandlestickSeries candles)
            {
                entries.Add(new LegendItem(label + " ↑", candles.RisingColor, i));
                entries.Add(new LegendItem(label + " ↓", candles.FallingColor, i));
            }
            else
            {
                entries.Add(new LegendItem(label, Color(s, i), i));
            }
        }

        var layout = model.Legend.Arrange(canvas, theme, new BarGeometry(0, top, width, height - top),
            customEntries == null ? entries : customEntries);
        layout.Paint();
        return layout.Remaining;
    }

    public void Draw(IChartCanvas canvas, ChartModel? model, double width, double height)
    {
        InvalidateModel(model);
        ResetHover();

        fixedPlot = false;
        treeBack = null;
        plot = default;
        clipTop = false;
        hits.Clear();
        slices.Clear();
        currentSeries = null;

        if (SelectedSlice != null
            && (model?.RenderSeries.Count != 1
                || model.RenderSeries[0] != selectedSeries
                || SelectedSlice.Index >= selectedSeries!.Items.Count
                || !selectedSeries.Items[SelectedSlice.Index].Equals(SelectedSlice.Point)))
            ClearSelection();

        if (model == null || width < 150 || height < 110) return;

        cachedModel = model;
        revision = model.Revision;
        theme = model.Theme;

        if (theme.Background != 0xffffff) canvas.Fill(0, 0, width, height, 0, theme.Background);

        var series = model.RenderSeries;
        if (model.DataBindingError is string bindingError)
        {
            Message(bindingError);
            return;
        }
        foreach (var item in series)
        {
            if (item is ColumnSeries { Stacking: StackMode.None })
            {
                continue;
            }
            if (item.Items.Any(p => p.IsRange))
            {
                Message("Dữ liệu khoảng cần Column hoặc Bar không xếp chồng");
                return;
            }
        }

        if (series.Any(s => s is FunnelSeries))
        {
            fixedPlot = true;
            DrawFunnel(canvas, model, width, height, Message);
            return;
        }

        if (series.Any(s => s is TreeMapSeries))
        {
            fixedPlot = true;
            DrawTreeMap(canvas, model, width, height, Message);
            return;
        }

        if (series.Any(s => s is HeatMapSeries))
        {
            fixedPlot = true;
            DrawHeatMap(canvas, model, width, height, Message);
            return;
        }

        if (series.Any(s => s is SankeySeries))
        {
            fixedPlot = true;
            DrawSankey(canvas, model, width, height, Message);
            return;
        }

        if (series.Any(s => s is RadarSeries))
        {
            fixedPlot = true;
            DrawRadar(canvas, model, width, height, Message);
            return;
        }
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

        if (series.GroupBy(s => s.Axis).Any(g => g.Select(s =>
            s is ColumnSeries { Stacking: StackMode.Percent } or AreaSeries { Stacking: StackMode.Percent })
            .Distinct().Count() > 1))
        {
            Message("Cần tách trục cho tỷ lệ 100% và giá trị thường");
            return;
        }

        foreach (var candles in series.OfType<CandlestickSeries>())
        {
            if (candles.Validate() is string error)
            {
                Message(error);
                return;
            }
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
        var defaults = canvas as IChartTextDefaults;
        var size = defaults?.FontSize ?? 12;
        var bold = defaults?.Bold ?? false;
        var lineHeight = Math.Ceiling(size * 1.4);
        var area = Header(canvas, model, width, height);
        var top = area.Y + padding + Math.Max(0, lineHeight / 2 - 12);
        var bottom = area.Y + area.Height - 25 - lineHeight - padding;
        if (bottom - top < 20) return;

        var target = (int)(horizontal ? area.Width / 100 : (bottom - top) / Math.Max(55, lineHeight * 1.5));
        var primary = ValueScale.Create(model, bars, ValueAxis.Primary, target);
        var other = secondary ? ValueScale.Create(model, bars, ValueAxis.Secondary, target) : null;

        if (primary == null || (secondary && other == null))
        {
            Message("Ngoài phạm vi hiển thị");
            return;
        }

        var showPrimary = series.Any(s => s.Axis == ValueAxis.Primary);
        var left = area.X + 26
            + (horizontal
                ? Math.Min(area.Width * .33, domain.Labels.Max(p => canvas.Measure(model.LimitXAxisLabel(domain.Format(p)), size, bold)))
                : showPrimary
                    ? AxisWidth(primary)
                    : 0);
        var right = area.X + area.Width - 22 - (other == null ? 0 : 10 + AxisWidth(other));
        if (right - left < 25) return;
        if (!domain.Arrange(horizontal ? top : left, horizontal ? bottom : right, padding)) return;

        plot = new BarGeometry(left, top, right - left, bottom - top);
        margin = Math.Max(8, padding);
        clipTop = primary.ClipsMaximum || other?.ClipsMaximum == true;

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
                var text = Fit(canvas, model.LimitXAxisLabel(domain.Format(point)), left - area.X - 26, size, bold);
                canvas.Text(text, left - 12 - canvas.Measure(text, size, bold), pos - lineHeight / 2, size, Muted, bold);
                nextLabel = pos + lineHeight;
            }
            else
            {
                if (domain.ContinuousTicks) canvas.Line(pos, top, pos, bottom, theme.Grid, 1);
                if (pos < nextLabel || pos - lastMeasurement < 6) continue;
                lastMeasurement = pos;
                var text = Fit(canvas, model.LimitXAxisLabel(domain.Format(point)), Math.Max(35, (right - left) / 3), size, bold);
                var length = canvas.Measure(text, size, bold);
                var x = Math.Min(right + 16 - length, Math.Max(left - 12, pos - length / 2));
                if (x < nextLabel) continue;
                canvas.Text(text, x, bottom + padding + 13, size, Muted, bold);
                nextLabel = x + length + 12;
            }
        }

        var slotWidth = Math.Min(70, domain.Band * ZoomFactor * .74 / Math.Max(1, bars.SlotCount));
        var clip = canvas as IClipCanvas;
        clip?.PushClip(left - margin, top - TopMargin, right - left + 2 * margin, bottom - top + margin + TopMargin);
        try
        {
            var lowerAreas = new Dictionary<ValueAxis, AreaSeries>();
            foreach (var i in Enumerable.Range(0, series.Count).OrderBy(i => series[i].DrawOrder))
            {
                var s = series[i];
                var axis = s.Axis == ValueAxis.Secondary ? other! : primary;
                (canvas as MotionScene)?.Begin(s, plot, s.UsesColumnSlot && s.RequiresZero ? Project(axis, 0) : 0);

                var offset = s.UsesColumnSlot ? (bars.Slots[i] - (bars.SlotCount - 1) / 2.0) * slotWidth : 0;

                var context = new SeriesContext(canvas, Color(s, i), Position, v => Project(axis, v),
                    slotWidth, offset, Name(s, i), domain.Format, axis.Format,
                    read => hits.Add(new Hit(s, null, default, read)), bars.Segments[i], maximumSize, plot, theme,
                    (p, bounds, read) => hits.Add(new Hit(s, p, bounds, read)));
                if (s is AreaSeries { Stacking: not StackMode.None } current)
                {
                    lowerAreas.TryGetValue(s.Axis, out var lower);
                    context.LowerArea = lower;
                    lowerAreas[s.Axis] = current;
                }
                s.Draw(context);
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

        double AxisWidth(ValueScale axis) => axis.Ticks.Max(v => canvas.Measure(axis.TickText(v), size, bold));
        double Position(ChartPoint p) => horizontal ? ViewY(domain.Position(p)) : ViewX(domain.Position(p));

        double Project(ValueScale scale, double v) => horizontal
            ? ViewX(left + scale.Ratio(v) * (right - left))
            : ViewY(bottom - scale.Ratio(v) * (bottom - top));

        void DrawScale(ValueScale scale, bool onRight, bool grid)
        {
            var next = area.X;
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
                var w = canvas.Measure(text, size, bold);
                var line = tick == 0 ? theme.Baseline : theme.Grid;

                if (horizontal)
                {
                    canvas.Line(pos, top, pos, bottom, line, 1);
                    var x = Math.Min(area.X + area.Width - w - 5, pos - w / 2);
                    if (x < next) continue;
                    canvas.Text(text, x, bottom + 13, size, Muted, bold);
                    next = x + w + 8;
                }
                else
                {
                    if (grid) canvas.Line(left, pos, right, pos, line, 1);
                    if (onRight) canvas.Line(right, pos, right + 5, pos, Muted, 1);
                    canvas.Text(text, onRight ? right + 10 : left - 12 - w, pos - lineHeight / 2, size, Muted, bold);
                }
            }
        }
    }
}
