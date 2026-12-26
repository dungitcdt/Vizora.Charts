using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public sealed partial class ChartRenderer
{
    private void DrawFunnel(IChartCanvas canvas, ChartModel model, double width, double height, Action<string> message)
    {
        if (model.Series.Count != 1 || model.Series[0] is not FunnelSeries series || series.Axis != ValueAxis.Primary)
        {
            message(model.Localization[ChartTextKey.FunnelSeries]);
            return;
        }

        if (canvas is not IPolygonCanvas polygons)
        {
            message(model.Localization[ChartTextKey.FunnelCanvas]);
            return;
        }

        var points = series.Items;
        var names = new HashSet<string>();
        foreach (var point in points)
        {
            if (point.Category == null || !names.Add(point.Category) || point.Y is not double value || value < 0 ||
                point.Open != null || point.GroupPath != null || point.Row != null || point.Target != null ||
                point.WaterfallKind != WaterfallPointKind.Change)
            {
                message(model.Localization[ChartTextKey.FunnelStages]);
                return;
            }
        }

        var maximum = points.Select(p => p.Y!.Value).DefaultIfEmpty().Max();
        if (maximum == 0)
        {
            message(model.Localization[ChartTextKey.FunnelPositive]);
            return;
        }

        var labels = points.Select(p => model.LabelFormatter?.Invoke(p) ?? p.Category!).ToArray();
        var entries = labels.Select((label, i) => new LegendItem(label, series.GetPointColor(points[i], series.StageColor(i, theme)), i)).ToArray();
        var area = Header(canvas, model, width, height, entries);
        var size = (canvas as IChartTextDefaults)?.FontSize ?? 12;
        var bold = (canvas as IChartTextDefaults)?.Bold ?? false;
        var values = points.Select(p => model.FormatSeriesValue(p.Y!.Value, series)).ToArray();
        var rates = new string[points.Count];
        for (var i = 0; i < points.Count; i++)
        {
            var previous = points[Math.Max(0, i - 1)].Y!.Value;
            var rate = previous > 0 ? points[i].Y!.Value / previous * 100 : double.NaN;
            if (model.HideZeroValues && points[i].Y == 0)
            {
                rates[i] = "";
                continue;
            }
            rates[i] = double.IsInfinity(rate) || double.IsNaN(rate) ? "—" : $"{rate:0.#}%";
        }

        double Measure(string[] texts) => texts.Max(text => canvas.Measure(text, size, bold));
        var left = series.ShowLabels ? Math.Min(area.Width * .28, Measure(labels) + 24) : 0;
        var valueWidth = series.ShowValues ? Measure(values) : 0;
        var rateWidth = series.ShowPercentages ? Measure(rates) : 0;
        var spacing = valueWidth > 0 && rateWidth > 0 ? 14 : 0;
        var content = valueWidth + rateWidth + spacing;
        var right = content > 0 ? Math.Min(area.Width * .34, content + 24) : 0;
        if (content + 16 > right && valueWidth > 0 && rateWidth > 0)
        {
            rateWidth = 0;
            spacing = 0;
        }
        plot = new BarGeometry(area.X + 20 + left, area.Y + 10, area.Width - 40 - left - right, area.Height - 26);
        margin = 6;
        var count = points.Count;
        var gap = Math.Min(series.StageGap, plot.Height / count * .4);
        var usableHeight = plot.Height - gap * (count - 1);
        if (usableHeight < count || plot.Width < 8)
        {
            plot = default;
            message(model.Localization[ChartTextKey.FunnelSpace]);
            return;
        }

        var center = plot.X + plot.Width / 2;
        var pyramid = series.Shape == FunnelShape.Pyramid;
        var shaped = pyramid || series.NeckHeight > 0 || series.NeckWidth > 0;
        var total = points.Sum(p => p.Y!.Value / maximum);
        var edges = new double[count + 1];
        var widths = new double[count + 1];
        var neck = usableHeight * (1 - series.NeckHeight);
        var neckWidth = series.NeckWidth > 0 ? series.NeckWidth :
            Math.Max(.05, points[count - 1].Y!.Value / maximum);
        var bend = !pyramid && series.NeckHeight > 0;
        double Profile(double offset)
        {
            var fraction = pyramid ? offset / usableHeight :
                1 - (1 - neckWidth) * Math.Min(1, offset / neck);
            return fraction * plot.Width / 2;
        }
        for (var i = 0; i <= count; i++)
        {
            if (i > 0)
            {
                var weight = shaped ? points[i - 1].Y!.Value / maximum / total : 1d / count;
                edges[i] = i == count ? usableHeight : Math.Min(usableHeight, edges[i - 1] + usableHeight * weight);
            }
            widths[i] = shaped ? Profile(edges[i]) : points[Math.Min(i, count - 1)].Y!.Value / maximum * plot.Width / 2;
        }
        var motion = canvas as ISeriesMotionCanvas;
        motion?.Begin(series, plot, 0);
        for (var i = 0; i < count; i++)
        {
            var point = points[i];
            var color = series.GetPointColor(points[i], series.StageColor(i, theme));
            var offset = edges[i];
            var row = edges[i + 1] - offset;
            if (row <= 0)
            {
                continue;
            }
            var top = plot.Y + offset + i * gap;
            var upper = widths[i];
            var lower = widths[i + 1];
            var extent = Math.Max(upper, lower);
            var bounds = new BarGeometry(center - extent, top, extent * 2, row);
            var tooltip = ChartModel.JoinValues(labels[i], "   ·   ", values[i]);
            if (i > 0 && rates[i].Length > 0)
            {
                tooltip += "   ·   " + model.Localization.Format(ChartTextKey.Comparison, rates[i], labels[i - 1]);
            }

            (double X, double Y)[] Outline(double extra)
            {
                var corners = new List<(double X, double Y)>
                {
                    (center - upper - extra, top),
                    (center + upper + extra, top)
                };
                var crosses = bend && offset < neck && offset + row > neck;
                if (crosses)
                {
                    corners.Add((center + Profile(neck) + extra, top + neck - offset));
                }
                corners.Add((center + lower + extra, top + row));
                corners.Add((center - lower - extra, top + row));
                if (crosses)
                {
                    corners.Add((center - Profile(neck) - extra, top + neck - offset));
                }
                return corners.ToArray();
            }

            string? Read(double x, double y)
            {
                if (y < top || y >= top + row)
                {
                    return null;
                }
                var half = shaped ? Profile(offset + y - top) : upper + (lower - upper) * ((y - top) / row);
                return Math.Abs(x - center) <= Math.Max(half, 2) ? tooltip : null;
            }

            var hit = new Hit(series, point, bounds, Read);
            hit.Highlight = (overlay, t) =>
            {
                if (overlay is IPolygonCanvas layer)
                {
                    series.DrawStage(layer, point, Outline(5 * t), color, (byte)(180 * t));
                }
            };
            hits.Add(hit);
            var outline = Outline(0);
            series.DrawStage(polygons, point, outline, color, 255);
            if (Matches(hit))
            {
                for (var edge = 0; edge < outline.Length; edge++)
                {
                    var from = outline[edge];
                    var to = outline[(edge + 1) % outline.Length];
                    canvas.Line(from.X, from.Y, to.X, to.Y, Ink, 2);
                }
            }
        }
        motion?.End();

        for (var i = 0; i < count; i++)
        {
            if (edges[i + 1] - edges[i] < size * 1.4)
            {
                continue;
            }
            var middle = (edges[i] + edges[i + 1]) / 2;
            var y = plot.Y + i * gap + middle;
            var half = shaped ? Profile(middle) : (widths[i] + widths[i + 1]) / 2;
            if (left > 0)
            {
                var label = Fit(canvas, labels[i], left - 16, size, bold);
                series.DrawLabel(canvas, points[i], label, area.X + 16, y - size * .68, size, Ink, bold);
                canvas.Line(plot.X - 10, y, center - half - 5, y, theme.Grid, 1);
            }
            if (right > 0)
            {
                canvas.Line(center + half + 5, y, plot.X + plot.Width + 10, y, theme.Grid, 1);
                var edge = area.X + area.Width - 16;
                if (rateWidth > 0)
                {
                    var rate = Fit(canvas, rates[i], right - 16, size, bold);
                    series.DrawLabel(canvas, points[i], rate, edge - canvas.Measure(rate, size, bold), y - size * .68, size, Muted, bold);
                    edge -= rateWidth + spacing;
                }
                if (valueWidth > 0)
                {
                    var amount = Fit(canvas, values[i], right - 16, size, bold);
                    series.DrawLabel(canvas, points[i], amount, edge - canvas.Measure(amount, size, bold), y - size * .68, size, Ink, bold);
                }
            }
        }
    }
}
