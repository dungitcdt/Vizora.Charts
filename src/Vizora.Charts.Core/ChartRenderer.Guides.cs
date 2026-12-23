using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public sealed partial class ChartRenderer
{
    private static void Stroke(IChartCanvas canvas, double x, double y, double x2, double y2,
        int color, double width, ChartDashStyle style)
    {
        if (style == ChartDashStyle.Solid)
        {
            canvas.Line(x, y, x2, y2, color, width);
            return;
        }
        var length = Math.Max(Math.Abs(y2 - y), Math.Abs(x2 - x));
        var dash = style == ChartDashStyle.Dot ? width : 5 * width;
        for (double start = 0; start < length; start += dash + Math.Max(3, 2 * width))
        {
            var a = start / length;
            var b = Math.Min(1, (start + dash) / length);
            canvas.Line(x + a * (x2 - x), y + a * (y2 - y),
                x + b * (x2 - x), y + b * (y2 - y), color, width);
        }
    }

    private void DrawGuides(IChartCanvas canvas, ChartModel model, Dictionary<ValueAxis, ValueScale> scales,
        Func<ValueScale, double, double> project, Func<double, double> xPosition, double size, bool strips)
    {
        var horizontal = horizontalChart;
        var left = plot.X;
        var top = plot.Y;
        var right = left + plot.Width;
        var bottom = top + plot.Height;
        var low = horizontal ? left : top;
        var high = horizontal ? right : bottom;
        if (strips)
        {
            foreach (var strip in model.StripLines)
            {
                if (!scales.TryGetValue(strip.Axis, out var scale) && !strip.OnXAxis)
                {
                    continue;
                }
                var alongX = strip.OnXAxis != horizontal;
                var p = strip.OnXAxis ? xPosition(strip.Start) : project(scale!, strip.Start);
                var q = strip.OnXAxis ? xPosition(strip.End) : project(scale!, strip.End);
                var start = Math.Max(alongX ? left : top, Math.Min(p, q));
                var end = Math.Min(alongX ? right : bottom, Math.Max(p, q));
                if (end <= start)
                {
                    continue;
                }
                var color = HeatMapSeries.Blend(theme.Background, strip.Color, strip.Opacity);
                canvas.Fill(alongX ? start : left, alongX ? top : start,
                    alongX ? end - start : plot.Width, alongX ? plot.Height : end - start, 0, color);
                if (strip.Text.Length > 0 && end - start >= size * 1.5)
                {
                    canvas.Text(Fit(canvas, strip.Text, (alongX ? end - start : plot.Width) - 10, size),
                        (alongX ? start : left) + 5, (alongX ? top : start) + 2, size, Ink);
                }
            }
            return;
        }

        foreach (var line in model.ConstantLines)
        {
            if (!scales.TryGetValue(line.Axis, out var scale))
            {
                continue;
            }
            var value = line.Value;
            if (line.Statistic != LineStatistic.Custom)
            {
                var values = model.RenderSeries.Where(s => s.Axis == line.Axis)
                    .SelectMany(s => s.Items).Where(p => p.Y.HasValue).Select(p => p.Y!.Value).ToArray();
                if (values.Length == 0)
                {
                    continue;
                }
                value = line.Statistic switch
                {
                    LineStatistic.Minimum => values.Min(),
                    LineStatistic.Maximum => values.Max(),
                    LineStatistic.Median => Median(values),
                    _ => values.Average()
                };
            }
            var pos = project(scale, value);
            if (pos < low || pos > high)
            {
                continue;
            }
            Stroke(canvas, horizontal ? pos : left, horizontal ? top : pos,
                horizontal ? pos : right, horizontal ? bottom : pos, line.Color, line.Width, line.DashStyle);
            if (line.Text.Length > 0)
            {
                var label = Fit(canvas, line.Text.Replace("{value}", scale.TickText(value)), plot.Width - 12, size, true);
                var width = canvas.Measure(label, size, true);
                var x = Math.Min(right - width - 4, horizontal ? pos + 4 : right);
                var y = Math.Max(top, horizontal ? top + 2 : pos - size * 1.5);
                canvas.Fill(x - 3, y, width + 6, size * 1.4, 2, theme.Background);
                canvas.Text(label, x, y, size, line.Color, true);
            }
        }
    }

    private static double Median(double[] values)
    {
        Array.Sort(values);
        return values[(values.Length - 1) / 2] / 2 + values[values.Length / 2] / 2;
    }

    private int tablePage;
    internal BarGeometry? TableNext
    {
        get; private set;
    }

    private void DrawTable(IChartCanvas canvas, ChartModel model, DomainScale domain,
        Func<ChartPoint, double> position, BarGeometry bounds, double size)
    {
        var rowHeight = Math.Ceiling(size * 1.6) + 4;
        var capacity = (int)(bounds.Height / rowHeight) - 1;
        if (capacity < 1)
        {
            return;
        }
        var columns = model.RenderSeries.SelectMany(s => s.Items)
            .GroupBy(p => (p.Category, p.X)).Select(g => g.First())
            .Where(p =>
            {
                var pos = position(p);
                return horizontalChart ? pos >= plot.Y && pos <= plot.Y + plot.Height
                    : pos >= plot.X && pos <= plot.X + plot.Width;
            }).OrderBy(position).ToArray();
        var firstWidth = Math.Min(bounds.Width * .32, 150);
        var count = Math.Min(columns.Length, Math.Max(1, (int)((bounds.Width - firstWidth) / 62)));
        if (count == 0)
        {
            return;
        }
        var columnPages = (columns.Length + count - 1) / count;
        var pages = columnPages * ((model.RenderSeries.Count + capacity - 1) / capacity);
        tablePage %= pages;
        var skip = tablePage / columnPages * capacity;
        columns = columns.Skip(tablePage % columnPages * count).Take(count).ToArray();
        count = columns.Length;
        var cell = (bounds.Width - firstWidth) / count;
        var x = bounds.X + firstWidth;
        var y = bounds.Y;
        canvas.Fill(bounds.X, y, bounds.Width, rowHeight, 3, theme.Highlight);
        if (pages > 1)
        {
            TableNext = new BarGeometry(bounds.X, y, firstWidth, rowHeight);
        }
        canvas.Text(pages > 1 ? $"{tablePage + 1}/{pages}  ›" : model.Localization[ChartTextKey.SeriesHeader], bounds.X + 6, y + 3, size, Ink, true);
        for (var i = 0; i < count; i++)
        {
            canvas.Text(Fit(canvas, domain.Format(columns[i]), cell - 8, size, true), x + i * cell, y + 3, size, Ink, true);
        }
        foreach (var series in model.RenderSeries.Skip(skip).Take(capacity))
        {
            y += rowHeight;
            var index = model.CurrentSeries.IndexOfSeries(series);
            var values = series.Items.GroupBy(p => (p.Category, p.X)).ToDictionary(g => g.Key, g => g.First());
            canvas.Fill(bounds.X + 6, y + rowHeight / 2 - 4, 8, 8, 2, Color(series, index));
            canvas.Text(Fit(canvas, Name(series, index), firstWidth - 25, size), bounds.X + 20, y + 3, size, Ink);
            for (var i = 0; i < count; i++)
            {
                var key = (columns[i].Category, columns[i].X);
                var text = "—";
                if (values.TryGetValue(key, out var p) && p.Y is double value)
                {
                    var start = p.IsRange ? model.FormatSeriesValue(p.Low!.Value, series) : "";
                    text = ChartModel.JoinValues(start, "–", model.FormatSeriesValue(value, series));
                }
                canvas.Text(Fit(canvas, text, cell - 8, size), x + cell * i, y + 3, size, Ink);
            }
            canvas.Line(bounds.X, y + rowHeight, bounds.X + bounds.Width, y + rowHeight, theme.Grid, 1);
        }
    }
}
