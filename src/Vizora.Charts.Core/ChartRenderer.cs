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
        if (SharedText(x, y) is string shared)
        {
            return shared;
        }
        if (slices.Count > 0)
        {
            return SliceAt(x, y)?.Tooltip;
        }

        if (!InPlot(x, y))
        {
            return null;
        }

        for (var i = hits.Count - 1; i >= 0; i--)
        {
            var text = hits[i].Read(x, y);
            if (text != null)
            {
                return text;
            }
        }

        return null;
    }

    internal static string Fit(IChartCanvas canvas, string text, double width, double size = 12, bool bold = false)
    {
        if (canvas.Measure(text, size, bold) <= width)
        {
            return text;
        }

        var lo = 0;
        var hi = text.Length;
        while (hi - lo > 1)
        {
            var mid = (lo + hi) / 2;
            if (canvas.Measure(text.Substring(0, mid) + "…", size, bold) <= width)
            {
                lo = mid;
            }
            else
            {
                hi = mid;
            }
        }

        return text.Substring(0, lo) + "…";
    }

    private int Color(SeriesBase s, int i) => s.Color ?? theme.Palette[i % theme.Palette.Count];
    private string Name(SeriesBase s, int i) => string.IsNullOrWhiteSpace(s.Name)
        ? cachedModel!.Localization.Format(ChartTextKey.Series, i + 1)
        : s.Name;

    private BarGeometry Header(IChartCanvas canvas, ChartModel model, double width, double height,
        LegendItem[]? customEntries = null)
    {
        var top = 12d;
        var titleX = 16d;
        if (model.DrillDepth > 0)
        {
            var back = model.Localization[ChartTextKey.Back];
            var buttonWidth = Math.Min(canvas.Measure(back, 12, true) + 16, Math.Max(0, width - 24));
            upButton = new BarGeometry(12, top, buttonWidth, 27, 4);
            canvas.Fill(12, top, buttonWidth, 27, 4, theme.Highlight);
            canvas.Text(Fit(canvas, back, buttonWidth - 12, 12, true), 18, top + 4, 12, Ink, true);
            titleX = 22 + buttonWidth;
        }
        if (!string.IsNullOrEmpty(model.DisplayTitle) || model.DrillDepth > 0)
        {
            canvas.Text(Fit(canvas, model.DisplayTitle, width - titleX - 16, 19, true), titleX, top, 19, Ink, true);
            top += 36;
        }

        var entries = new List<LegendItem>();

        for (var i = 0; i < model.CurrentSeries.Count; i++)
        {
            var s = model.CurrentSeries[i];
            var suffix = s.Axis switch
            {
                ValueAxis.Primary => "",
                ValueAxis.Secondary => model.Localization[ChartTextKey.SecondaryAxis],
                _ => $" (Y{(int)s.Axis + 1})"
            };
            var label = Name(s, i) + suffix;

            if (s is WaterfallSeries waterfall)
            {
                entries.Add(new LegendItem(model.Localization[ChartTextKey.Increase], waterfall.IncreaseColor, i));
                entries.Add(new LegendItem(model.Localization[ChartTextKey.Decrease], waterfall.DecreaseColor, i));
                entries.Add(new LegendItem(model.Localization[ChartTextKey.Total], Color(s, i), i));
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
        if (model.Legend.Interactive && customEntries == null)
        {
            for (var i = 0; i < layout.Rows.Count; i++)
            {
                var row = layout.Rows[i];
                var item = model.CurrentSeries[entries[i].Index];
                legendRows.Add((row, item));
                if (!model.IsSeriesVisible(item))
                {
                    canvas.Line(row.X, row.Y + row.Height / 2, row.X + row.Width, row.Y + row.Height / 2, Muted, 1);
                }
            }
        }
        return layout.Remaining;
    }

    public void Draw(IChartCanvas canvas, ChartModel? model, double width, double height)
    {
        InvalidateModel(model);
        ResetHover();

        TableNext = null;
        upButton = null;
        legendRows.Clear();
        groups.Clear();
        cartesian = false;
        fixedPlot = false;
        treeBack = null;
        plot = default;
        clipTop = false;
        clipBottom = false;
        hits.Clear();
        slices.Clear();
        currentSeries = null;

        if (SelectedSlice != null
            && (model?.RenderSeries.Count != 1
                || model.RenderSeries[0] != selectedSeries
                || SelectedSlice.Index >= selectedSeries!.Items.Count
                || !selectedSeries.Items[SelectedSlice.Index].Equals(SelectedSlice.Point)))
        {
            ClearSelection();
        }

        if (model == null || width < 150 || height < 110)
        {
            return;
        }

        cachedModel = model;
        revision = model.Revision;
        theme = model.Theme;
        var pixels = PixelSnapper.Configure(canvas, model);

        if (theme.Background != 0xffffff)
        {
            canvas.Fill(0, 0, width, height, 0, theme.Background);
        }

        var series = model.RenderSeries;
        if (model.DataBindingError is string bindingError)
        {
            Message(bindingError);
            return;
        }
        if (series.Count == 0 && model.CurrentSeries.Count > 0)
        {
            Header(canvas, model, width, height);
            Message(model.Localization[ChartTextKey.NoSeries]);
            return;
        }
        foreach (var item in series)
        {
            if (item is IRangeSeries { Stacking: StackMode.None })
            {
                continue;
            }
            if (item.Items.Any(p => p.IsRange))
            {
                Message(model.Localization[ChartTextKey.RangeSeries]);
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
                Message(model.Localization[ChartTextKey.PieSeries]);
                return;
            }

            if (canvas is not ICircularCanvas circular)
            {
                throw new NotSupportedException("Pie and Doughnut require ICircularCanvas.");
            }

            DrawCircular(circular, model, (CircularSeries)series[0], width, height);
            return;
        }

        var all = series.SelectMany(s => s.Items.Where(p => !s.UsesPointSize || p.Size > 0)).ToArray();
        if (!all.Any(p => p.Y.HasValue))
        {
            if (model.Legend.Interactive)
            {
                Header(canvas, model, width, height);
            }
            Message(model.Localization[ChartTextKey.NoData]);
            return;
        }

        if (all.Any(p => p.Kind != all[0].Kind))
        {
            Message(model.Localization[ChartTextKey.MixedX]);
            return;
        }

        var horizontal = series[0].IsHorizontal;
        cartesian = true;
        horizontalChart = horizontal;
        var secondary = series.Any(s => s.Axis != ValueAxis.Primary);
        if (series.Any(s => s.IsHorizontal != horizontal))
        {
            Message(model.Localization[ChartTextKey.MixedOrientation]);
            return;
        }

        if (horizontal && secondary)
        {
            Message(model.Localization[ChartTextKey.BarAxis]);
            return;
        }

        if (series.GroupBy(s => s.Axis).Any(g => g.Select(s =>
            s is ColumnSeries { Stacking: StackMode.Percent } or AreaSeries { Stacking: StackMode.Percent })
            .Distinct().Count() > 1))
        {
            Message(model.Localization[ChartTextKey.MixedPercent]);
            return;
        }

        foreach (var candles in series.OfType<CandlestickSeries>())
        {
            if (candles.Validate() is ChartTextKey error)
            {
                Message(model.Localization[error]);
                return;
            }
        }

        var bars = new BarLayout(series, model.Localization);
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
        var categories = model.AxisX;
        var keys = series.Select(s => s.Axis).Distinct().OrderBy(a => a).ToArray();
        var showTitles = keys.Any(k => model.GetAxis(k).Visible && model.GetAxis(k).Title.Length > 0);
        var tableHeight = model.ShowDataTable
            ? Math.Min(area.Height * .38, (series.Count + 1) * (Math.Ceiling(size * 1.6) + 4)) : 0;
        var angle = categories.LabelAngle;
        if (categories.AutoRotate && domain.Labels.Length > 1 && angle == 0 &&
            domain.Labels.Take(100).Any(p => canvas.Measure(model.LimitXAxisLabel(domain.Format(p)), size, bold) >
                area.Width * ZoomFactor * categories.LabelInterval / domain.Labels.Length))
        {
            angle = -45;
        }
        var reserve = !horizontal && categories.Visible
            ? angle != 0 ? 54 : categories.WrapLabels ? lineHeight : 0 : 0;
        var top = area.Y + padding + Math.Max(0, lineHeight / 2 - 12) + (showTitles ? lineHeight + 5 : 0);
        var bottom = area.Y + area.Height - 25 - lineHeight - padding - tableHeight - reserve
            - (categories.Visible && categories.Title.Length > 0 ? lineHeight + 4 : 0);
        if (bottom - top < 20)
        {
            return;
        }

        var target = (int)(horizontal ? area.Width / 100 : (bottom - top) / Math.Max(55, lineHeight * 1.5));
        var scales = new Dictionary<ValueAxis, ValueScale>();
        foreach (var key in keys)
        {
            var scale = ValueScale.Create(model, bars, key, target);
            if (scale == null)
            {
                Message(model.GetAxis(key).Logarithmic ? model.Localization[ChartTextKey.LogPositive] : model.Localization[ChartTextKey.OutOfRange]);
                return;
            }
            scales.Add(key, scale);
        }

        var visibleKeys = keys.Where(k => model.GetAxis(k).Visible).ToArray();
        var left = area.X + 26;
        if (horizontal && categories.Visible)
        {
            left += Math.Min(area.Width * .33, domain.Labels.Max(p =>
                canvas.Measure(model.LimitXAxisLabel(domain.Format(p)), size, bold)));
        }
        else if (!horizontal && visibleKeys.Contains(ValueAxis.Primary))
        {
            left += AxisWidth(scales[ValueAxis.Primary]);
        }

        var right = area.X + area.Width - 22;
        var edges = new Dictionary<ValueAxis, double>();
        foreach (var key in visibleKeys.Reverse())
        {
            if (key != ValueAxis.Primary)
            {
                right -= 10 + AxisWidth(scales[key]);
            }
            edges[key] = right;
        }
        if (right - left < 25)
        {
            return;
        }

        if (!domain.Arrange(horizontal ? top : left, horizontal ? bottom : right, padding))
        {
            return;
        }

        plot = new BarGeometry(left, top, right - left, bottom - top);
        margin = Math.Max(8, padding);
        clipTop = scales.Values.Any(s => s.Reversed ? s.ClipsMinimum : s.ClipsMaximum);
        clipBottom = scales.Values.Any(s => s.Reversed ? s.ClipsMaximum : s.ClipsMinimum);
        DrawGuides(canvas, model, scales, Project, key => ViewDomain(domain.PositionAt(key)), size, true);
        for (var i = 0; i < visibleKeys.Length; i++)
        {
            var key = visibleKeys[i];
            var options = model.GetAxis(key);
            DrawScale(scales[key], key != ValueAxis.Primary, i == 0, options, edges[key]);
            if (options.Title.Length > 0)
            {
                var room = area.Width / visibleKeys.Length;
                var title = Fit(canvas, options.Title, room - 12, size, true);
                canvas.Text(title, area.X + i * room + 12, area.Y, size, Ink, true);
            }
        }

        if (categories.Visible && categories.Title.Length > 0)
        {
            var title = Fit(canvas, categories.Title, plot.Width, size, true);
            canvas.Text(title, left + (plot.Width - canvas.Measure(title, size, true)) / 2,
                bottom + padding + 16 + lineHeight + reserve, size, Ink, true);
        }
        if (model.ShowDataTable)
        {
            DrawTable(canvas, model, domain, Position, new BarGeometry(area.X + 14,
                area.Y + area.Height - tableHeight, area.Width - 28, tableHeight), size);
        }

        var nextLabel = 0d;
        var lastMeasurement = double.NegativeInfinity;
        var labels = domain.VisibleLabels(horizontal ? offsetY : offsetX, ZoomFactor);
        if (categories.Reversed)
        {
            labels = labels.Reverse();
        }
        var labelIndex = 0;
        foreach (var point in labels)
        {
            if (!categories.Visible)
            {
                break;
            }
            if (labelIndex++ % categories.LabelInterval != 0)
            {
                continue;
            }
            var pos = Position(point);
            if (pos < (horizontal ? top : left) - .01 || pos > (horizontal ? bottom : right) + .01)
            {
                continue;
            }

            if (horizontal)
            {
                if (pos < nextLabel)
                {
                    continue;
                }

                var text = Fit(canvas, model.LimitXAxisLabel(domain.Format(point)), left - area.X - 26, size, bold);
                canvas.Text(text, left - 12 - canvas.Measure(text, size, bold), pos - lineHeight / 2, size, Muted, bold);
                nextLabel = pos + lineHeight;
            }
            else
            {
                if (domain.ContinuousTicks && categories.ShowGrid)
                {
                    Stroke(canvas, pos, top, pos, bottom, categories.GridColor ?? theme.Grid,
                        categories.GridWidth, categories.GridDashStyle);
                }
                if (pos < nextLabel || pos - lastMeasurement < 6)
                {
                    continue;
                }

                lastMeasurement = pos;
                var label = model.LimitXAxisLabel(domain.Format(point));
                if (angle != 0 && canvas is IRotatedTextCanvas rotated)
                {
                    var tilted = Fit(canvas, label, 58, size, bold);
                    var a = angle * Math.PI / 180;
                    var widthNeeded = canvas.Measure(tilted, size, bold) * Math.Cos(a);
                    var start = Math.Max(area.X + 9, Math.Min(pos - widthNeeded / 2, area.X + area.Width - widthNeeded - 9));
                    if (start >= nextLabel)
                    {
                        rotated.RotatedText(tilted, start, bottom + padding + 18 + (angle < 0 ? -58 * Math.Sin(a) : 0),
                            angle, size, Muted, bold);
                        nextLabel = start + widthNeeded + 9;
                    }
                    continue;
                }
                if (categories.WrapLabels && label.Contains(" "))
                {
                    var room = Math.Max(35, domain.Band * ZoomFactor * categories.LabelInterval - 6);
                    var split = label.LastIndexOf(' ', label.Length / 2);
                    if (split > 0 && canvas.Measure(label, size, bold) > room)
                    {
                        foreach (var part in new[] { label.Substring(0, split), label.Substring(split + 1) }.Select((v, j) => (v, j)))
                        {
                            var row = Fit(canvas, part.v, room, size, bold);
                            canvas.Text(row, pos - canvas.Measure(row, size, bold) / 2,
                                bottom + padding + 13 + part.j * lineHeight, size, Muted, bold);
                        }
                        nextLabel = pos + room / 2;
                        continue;
                    }
                }
                var text = Fit(canvas, label, Math.Max(35, (right - left) / 3), size, bold);
                var length = canvas.Measure(text, size, bold);
                var x = Math.Min(right + 16 - length, Math.Max(left - 12, pos - length / 2));
                if (x < nextLabel)
                {
                    continue;
                }

                canvas.Text(text, x, bottom + padding + 13, size, Muted, bold);
                nextLabel = x + length + 12;
            }
        }

        var slotWidth = bars.SlotCount == 1 && series.Any(s => s is ColumnSeries { FillCategoryBand: true })
            ? domain.Band * ZoomFactor
            : Math.Min(70, domain.Band * ZoomFactor * .74 / Math.Max(1, bars.SlotCount));
        var clip = canvas as IClipCanvas;
        clip?.PushClip(left - margin, top - TopMargin, right - left + 2 * margin, bottom - top + BottomMargin + TopMargin);
        try
        {
            var lowerAreas = new Dictionary<ValueAxis, AreaSeries>();
            foreach (var i in Enumerable.Range(0, series.Count).OrderBy(i => series[i].DrawOrder))
            {
                var s = series[i];
                var axis = scales[s.Axis];
                (canvas as ISeriesMotionCanvas)?.Begin(s, plot, s.UsesColumnSlot && s.RequiresZero ? Project(axis, 0) : 0);

                var offset = s.UsesColumnSlot ? (bars.Slots[i] - (bars.SlotCount - 1) / 2.0) * slotWidth : 0;

                var originalIndex = model.CurrentSeries.IndexOfSeries(s);
                var context = new SeriesContext(canvas, Color(s, originalIndex), Position, v => Project(axis, v),
                    slotWidth, offset, Name(s, originalIndex), domain.Format, v => model.FormatSeriesValue(v, s),
                    read => hits.Add(new Hit(s, null, default, read)), bars.Segments[i], maximumSize, plot, theme,
                    (p, bounds, read) => hits.Add(new Hit(s, p, bounds, read)));
                context.Localization = model.Localization;
                context.NumberFormat = model.NumberFormat;
                if (s is AreaSeries { Stacking: not StackMode.None } current)
                {
                    lowerAreas.TryGetValue(s.Axis, out var lower);
                    context.LowerArea = lower;
                    lowerAreas[s.Axis] = current;
                }
                if (pixels != null)
                {
                    pixels.SmoothLines = s is LineSeries;
                }
                s.Draw(context);
            }

            if (pixels != null)
            {
                pixels.SmoothLines = false;
            }
            (canvas as ISeriesMotionCanvas)?.End();
            DrawGuides(canvas, model, scales, Project, key => ViewDomain(domain.PositionAt(key)), size, false);
            if (model.SharedTooltip)
            {
                BuildGroups(Position, domain);
            }
            DrawSelection(canvas);
            if (series.Any(s => s.DataLabel.Visible))
            {
                DrawDataLabels(canvas, model, size, bold);
            }
        }
        finally
        {
            clip?.PopClip();
        }

        return;

        void Message(string text)
        {
            text = Fit(canvas, text, width - 12, 14);
            canvas.Text(text, (width - canvas.Measure(text, 14)) / 2, height / 2 - 10, 14, Muted);
        }

        double AxisWidth(ValueScale axis) => axis.Ticks.Max(v => canvas.Measure(axis.TickText(v), size, bold));
        double Position(ChartPoint p) => ViewDomain(domain.Position(p));

        double ViewDomain(double pos)
        {
            if (categories.Reversed)
            {
                pos = (horizontal ? top + bottom : left + right) - pos;
            }
            return horizontal ? ViewY(pos) : ViewX(pos);
        }

        double Project(ValueScale scale, double v) => horizontal
            ? ViewX(left + scale.Ratio(v) * (right - left))
            : ViewY(bottom - scale.Ratio(v) * (bottom - top));

        void DrawScale(ValueScale scale, bool onRight, bool grid, NumericAxis options, double edge)
        {
            var next = area.X;
            var begin = horizontal ? offsetX / ZoomFactor : 1 - (offsetY + 1) / ZoomFactor;
            if (scale.Reversed)
            {
                begin = 1 - begin - 1 / ZoomFactor;
            }
            var ticks = ZoomFactor == 1 || scale.Logarithmic || scale.FixedInterval
                ? scale.Ticks
                : ValueScale.NiceTicks(scale.Value(begin),
                    scale.Value(begin + 1 / ZoomFactor), target)
                ?? scale.Ticks;

            foreach (var tick in scale.Reversed ? ticks.Reverse() : ticks)
            {
                var pos = Project(scale, tick);
                if (pos < (horizontal ? left : top) - .01 || pos > (horizontal ? right : bottom) + .01)
                {
                    continue;
                }

                var text = scale.TickText(tick);
                var w = canvas.Measure(text, size, bold);
                var line = options.GridColor ?? (tick == 0 ? theme.Baseline : theme.Grid);

                if (horizontal)
                {
                    if (options.ShowGrid)
                    {
                        Stroke(canvas, pos, top, pos, bottom, line, options.GridWidth, options.GridDashStyle);
                    }
                    var x = Math.Min(area.X + area.Width - w - 5, pos - w / 2);
                    if (x < next)
                    {
                        continue;
                    }

                    canvas.Text(text, x, bottom + 13, size, Muted, bold);
                    next = x + w + 8;
                }
                else
                {
                    if (grid && options.ShowGrid)
                    {
                        Stroke(canvas, left, pos, right, pos, line, options.GridWidth, options.GridDashStyle);
                    }
                    if (onRight)
                    {
                        canvas.Line(edge, pos, edge + 5, pos, Muted, 1);
                    }

                    canvas.Text(text, onRight ? edge + 10 : left - 12 - w, pos - lineHeight / 2, size, Muted, bold);
                }
            }
        }
    }
}
