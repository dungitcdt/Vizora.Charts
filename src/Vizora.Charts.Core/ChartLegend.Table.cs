using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public partial class ChartLegend
{
    // Automatic circular legends keep the value and percentage columns.
    internal Layout ArrangeTable(ChartLocalization localization, IChartCanvas canvas, ChartTheme theme, BarGeometry area,
        IReadOnlyList<SliceInfo> slices, SliceInfo? selected, string name, string total)
    {
        var layout = new Layout(area);
        if (!Visible)
        {
            return layout;
        }

        var size = EffectiveFontSize(canvas);
        var isBold = EffectiveBold(canvas);
        var side = area.Width >= 500;
        var line = Math.Max(24, Math.Ceiling(size * 1.5) + 4);
        var band = line + 6;
        var plotWidth = side ? Math.Min(area.Width * .55, area.Width - 245) : area.Width;
        var plotHeight = side
            ? area.Height
            : Math.Max(area.Height * .52,
                area.Height - 2 * band - (line + 2) * slices.Count);

        var x = side ? plotWidth + 8 : 12;
        var width = area.Width - x - (side ? 32 : 12);
        var height = side ? area.Height : area.Height - plotHeight;
        var capacity = (int)((height - 2 * band) / line);

        if (width < 178 || capacity < 1 || (capacity == 1 && slices.Count > 1) || plotHeight < 64)
        {
            return Arrange(canvas, theme, area, slices.Select(s =>
                new LegendItem(s.Label, s.Color, s.Index, s == selected)).ToArray());
        }

        layout.Remaining = new BarGeometry(area.X, area.Y, plotWidth, plotHeight);
        var count = Math.Min(slices.Count, capacity);
        var visible = count < slices.Count ? count - 1 : count;
        var rowHeight = Math.Min(Math.Max(42, line), (height - 2 * band) / count);
        var y = area.Y + (side ? 0 : plotHeight) + Math.Max(0, (height - count * rowHeight - 2 * band) / 2);

        for (var i = 0; i < visible; i++)
        {
            layout.Rows.Add(new BarGeometry(x, y + band + i * rowHeight, width, rowHeight));
        }

        layout.Paint = () => WithFont(canvas, Paint);
        return layout;

        void Paint()
        {
            var ink = TextColor ?? theme.Foreground;
            var right = x + width - 9;
            var valueRight = right - width * .26;
            var valueWidth = Math.Min(width * .32, Math.Max(canvas.Measure(localization[ChartTextKey.Value], size, true) + 2,
                Math.Max(canvas.Measure(total, size, true), slices.Max(s => canvas.Measure(s.ValueText, size, isBold)))));
            var labelWidth = valueRight - valueWidth - x - 16;
            var percentageWidth = right - valueRight - 6;
            Text(string.IsNullOrWhiteSpace(name) ? localization[ChartTextKey.Category] : name, x + 9, y, labelWidth, true);
            Text(localization[ChartTextKey.Value], valueRight, y, valueWidth, true, true);
            Text(localization[ChartTextKey.Share], right, y, percentageWidth, true, true);

            canvas.Line(x, y + band - 3, x + width, y + band - 3, theme.Grid, 1);

            for (var i = 0; i < visible; i++)
            {
                var row = layout.Rows[i];
                var info = slices[i];
                var active = selected == info;
                if (active)
                {
                    canvas.Fill(row.X, row.Y, row.Width, row.Height, 5, theme.Highlight);
                }

                var item = new LegendItem(info.Label, info.Color, info.Index, active);
                DrawItem(canvas, item, new BarGeometry(row.X + 9, row.Y, labelWidth, row.Height), theme);
                var ty = row.Y + row.Height / 2 - size * .7;
                Text(info.ValueText, valueRight, ty, valueWidth, active, true);
                Text(info.PercentageText, right, ty, percentageWidth, active, true);
            }

            var bottom = y + band + visible * rowHeight;
            if (visible < slices.Count)
            {
                Text(localization.Format(ChartTextKey.MoreItems, slices.Count - visible), x + 9, bottom, width - 18);
                bottom += rowHeight;
            }

            canvas.Line(x, bottom, x + width, bottom, theme.Grid, 1);
            Text(localization[ChartTextKey.Total], x + 9, bottom + 5, labelWidth, true);
            Text(total, valueRight, bottom + 5, valueWidth, true, true);
            Text("100%", right, bottom + 5, percentageWidth, true, true);

            void Text(string text, double edge, double at, double max, bool strong = false, bool alignRight = false)
            {
                strong |= isBold;
                text = ChartRenderer.Fit(canvas, text, max, size, strong);
                canvas.Text(text, alignRight ? edge - canvas.Measure(text, size, strong) : edge,
                    at, size, ink, strong);
            }
        }
    }
}