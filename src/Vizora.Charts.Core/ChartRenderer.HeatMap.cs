using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public sealed partial class ChartRenderer
{
    private void DrawHeatMap(IChartCanvas canvas, ChartModel model, double width, double height, Action<string> message)
    {
        if (model.Series.Count != 1 || model.Series[0] is not HeatMapSeries series || series.Axis != ValueAxis.Primary)
        {
            message(model.Localization[ChartTextKey.HeatMapSeries]);
            return;
        }

        var rows = new Dictionary<string, int>();
        var columns = new Dictionary<string, int>();
        var keys = new HashSet<(string, string)>();
        var low = double.PositiveInfinity;
        var high = double.NegativeInfinity;
        foreach (var point in series.Items)
        {
            if (point.Column is not string column || point.Row is not string row)
            {
                message(model.Localization[ChartTextKey.HeatMapNames]);
                return;
            }

            if (!keys.Add((column, row)))
            {
                message(model.Localization[ChartTextKey.HeatMapDuplicate]);
                return;
            }

            if (!columns.ContainsKey(column))
            {
                columns.Add(column, columns.Count);
            }

            if (!rows.ContainsKey(row))
            {
                rows.Add(row, rows.Count);
            }

            if (point.Y is double value)
            {
                low = Math.Min(low, value);
                high = Math.Max(high, value);
            }
        }

        if (low > high)
        {
            message(model.Localization[ChartTextKey.NoData]);
            return;
        }

        var min = series.Minimum ?? Math.Min(low, series.Maximum ?? low);
        var max = series.Maximum ?? Math.Max(high, series.Minimum ?? high);
        if (min > max || (min == max && series.Minimum.HasValue && series.Maximum.HasValue))
        {
            message(model.Localization[ChartTextKey.Bounds]);
            return;
        }

        string Format(double value) => model.FormatSeriesValue(value, series);
        var scale = new List<LegendItem>();
        var steps = min == max ? 1 : 5;
        for (var i = 0; i < steps; i++)
        {
            var t = i / 4.0;
            var value = (1 - t) * min + t * max;
            scale.Add(new LegendItem(model.FormatAxisValue(value), series.CellColor(value, min, max), i));
        }

        var area = Header(canvas, model, width, height, scale.ToArray());
        var size = (canvas as IChartTextDefaults)?.FontSize ?? 12;
        var bold = (canvas as IChartTextDefaults)?.Bold ?? false;
        var labelWidth = Math.Min(area.Width * .24, rows.Keys.Max(r => canvas.Measure(r, size, bold)));
        var left = area.X + labelWidth + 26;
        var top = area.Y + size * 1.6 + 7;
        var w = (area.Width - labelWidth - 42) / columns.Count;
        var h = (area.Height - size * 1.6 - 23) / rows.Count;
        if (w < 1 || h < 1)
        {
            message(model.Localization[ChartTextKey.HeatMapSpace]);
            return;
        }

        plot = new BarGeometry(left, top, columns.Count * w, rows.Count * h);
        margin = 0;
        var gap = Math.Min(series.CellGap, Math.Min(w, h) * .4);
        var columnStep = Math.Max(1, (int)Math.Ceiling((columns.Keys.Max(c => canvas.Measure(c, size, bold)) + 8) / w));
        foreach (var column in columns)
        {
            if (column.Value % columnStep != 0)
            {
                continue;
            }

            var span = w * Math.Min(columnStep, columns.Count - column.Value);
            var label = Fit(canvas, model.LimitXAxisLabel(column.Key), span - 3, size, bold);
            var x = left + column.Value * w + Math.Max(0, (w - canvas.Measure(label, size, bold)) / 2);
            canvas.Text(label, x, area.Y + 1, size, Muted, bold);
        }

        var rowStep = Math.Max(1, (int)Math.Ceiling(size * 1.5 / h));
        foreach (var row in rows)
        {
            if (row.Value % rowStep != 0)
            {
                continue;
            }

            var label = Fit(canvas, row.Key, labelWidth, size, bold);
            var x = left - canvas.Measure(label, size, bold) - 10;
            canvas.Text(label, x, top + (row.Value + .5) * h - size * .7, size, Muted, bold);
        }

        var motion = canvas as ISeriesMotionCanvas;
        motion?.Begin(series, plot, 0);
        foreach (var point in series.Items)
        {
            if (point.Y is not double value)
            {
                continue;
            }

            var x = left + columns[point.Column!] * w;
            var y = top + rows[point.Row!] * h;
            var cell = new BarGeometry(x + gap / 2, y + gap / 2, w - gap, h - gap, series.CornerRadius);
            var color = series.GetPointColor(point, series.CellColor(value, min, max));
            series.DrawCell(canvas, point, cell, color);
            var text = Format(value);
            var tip = ChartModel.JoinValues($"{point.Row}   ·   {point.Column}", "   ·   ", text);
            hits.Add(new Hit(series, point, cell, (px, py) => cell.Contains(px, py) ? tip : null));

            if (series.ShowValues && text.Length > 0 && cell.Height >= size * 1.6)
            {
                var length = canvas.Measure(text, size, true);
                if (length + 6 <= cell.Width)
                {
                    series.DrawLabel(canvas, point, text, x + (w - length) / 2, y + h / 2 - size * .7, size, CellInk(color), true);
                }
            }
        }

        motion?.End();
        DrawSelection(canvas);
    }

    private static int CellInk(int color)
    {
        double Linear(int shift)
        {
            var c = ((color >> shift) & 255) / 255.0;
            return c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4);
        }

        var light = .2126 * Linear(16) + .7152 * Linear(8) + .0722 * Linear(0);
        return light > .179 ? 0x000000 : 0xffffff;
    }
}
