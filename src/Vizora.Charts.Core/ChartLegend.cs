using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public enum LegendPosition { Auto, Top, Bottom, Left, Right }

// Optional for third-party canvases. The legend restores the previous font after drawing.
public interface IChartFontCanvas : IChartCanvas
{
    string FontFamily { get; set; }
    bool Italic { get; set; }
}

public sealed class LegendItem
{
    public string Text { get; }
    public int Color { get; }
    public int Index { get; }
    public bool Selected { get; }

    internal LegendItem(string text, int color, int index, bool selected = false)
    {
        Text = text;
        Color = color;
        Index = index;
        Selected = selected;
    }
}

public partial class ChartLegend : ObservableObject
{
    private bool visible = true, bold, italic;
    private double fontSize = 13;
    private string fontFamily = "Segoe UI";
    private int? textColor;
    private LegendPosition position;

    public bool Visible { get => visible; set => Set(ref visible, value); }
    public LegendPosition Position { get => position; set => Set(ref position, value); }
    public bool Bold { get => bold; set => Set(ref bold, value); }
    public bool Italic { get => italic; set => Set(ref italic, value); }
    public int? TextColor { get => textColor; set => Set(ref textColor, value); }
    public string FontFamily
    {
        get => fontFamily;
        set => Set(ref fontFamily, string.IsNullOrWhiteSpace(value) ? "Segoe UI" : value);
    }
    public double FontSize
    {
        get => fontSize;
        set => Set(ref fontSize, value > 0 && !double.IsInfinity(value)
            ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    protected virtual void DrawMarker(IChartCanvas canvas, LegendItem item, BarGeometry bounds)
        => canvas.Fill(bounds.X, bounds.Y, bounds.Width, bounds.Height, 3, item.Color);

    protected virtual void DrawItem(IChartCanvas canvas, LegendItem item, BarGeometry bounds, ChartTheme theme)
    {
        var center = bounds.Y + bounds.Height / 2;
        DrawMarker(canvas, item, new BarGeometry(bounds.X, center - 5, 10, 10));
        var strong = Bold || item.Selected;
        var text = ChartRenderer.Fit(canvas, item.Text, bounds.Width - 17, FontSize, strong);
        canvas.Text(text, bounds.X + 17, center - FontSize * .7, FontSize,
            TextColor ?? (item.Selected ? theme.Foreground : theme.Muted), strong);
    }

    private void WithFont(IChartCanvas canvas, Action draw)
    {
        if (canvas is not IChartFontCanvas styled) { draw(); return; }
        var family = styled.FontFamily;
        var slant = styled.Italic;
        try
        {
            styled.FontFamily = FontFamily;
            styled.Italic = Italic;
            draw();
        }
        finally
        {
            styled.FontFamily = family;
            styled.Italic = slant;
        }
    }

    internal sealed class Layout
    {
        internal BarGeometry Remaining;
        internal readonly List<BarGeometry> Rows = new();
        internal Action Paint = () => { };
        internal Layout(BarGeometry area) => Remaining = area;
    }

    internal Layout Arrange(IChartCanvas canvas, ChartTheme theme, BarGeometry area,
        IReadOnlyList<LegendItem> items)
    {
        var result = new Layout(area);
        if (!Visible || items.Count == 0) return result;
        WithFont(canvas, Measure);
        return result;

        void Measure()
        {
            var side = Position is LegendPosition.Left or LegendPosition.Right;
            var line = Math.Ceiling(FontSize * 1.45) + 4;
            var maxWidth = side ? Math.Min(area.Width * .36, area.Width - 135) : area.Width - 32;
            var maxHeight = side ? area.Height - 12 : area.Height - 86;
            if (maxWidth < 40 || maxHeight < line) return;

            var rows = result.Rows;
            double x = 0, y = 0, widest = 0;
            foreach (var item in items)
            {
                var width = Math.Min(maxWidth, 18 + canvas.Measure(item.Text, FontSize, Bold || item.Selected));
                if (x > 0 && (side || x + width > maxWidth)) { x = 0; y += line; }
                if (y + line > maxHeight) break;
                rows.Add(new BarGeometry(x, y, width, line));
                x += width + 22;
                widest = Math.Max(widest, width);
            }
            var overflow = rows.Count < items.Count;
            var used = rows.Last();
            var height = used.Y + line;
            var reserve = side ? widest + 24 : height + 13;
            var left = Position == LegendPosition.Right ? area.Width - widest - 16 : 16;
            var top = Position == LegendPosition.Bottom ? area.Height - height - 8 : 0;
            result.Remaining = new BarGeometry(area.X + (Position == LegendPosition.Left ? reserve : 0),
                area.Y + (Position is LegendPosition.Auto or LegendPosition.Top ? reserve : 0),
                area.Width - (side ? reserve : 0), area.Height - (side ? 0 : reserve));
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                rows[i] = new BarGeometry(area.X + left + row.X, area.Y + top + row.Y, side ? widest : row.Width, line);
            }
            BarGeometry? more = null;
            if (overflow)
            {
                more = rows.Last();
                rows.RemoveAt(rows.Count - 1);
            }
            result.Paint = () => WithFont(canvas, () =>
            {
                for (int i = 0; i < rows.Count; i++)
                {
                    var row = rows[i];
                    if (items[i].Selected) canvas.Fill(row.X, row.Y, row.Width, row.Height, 4, theme.Highlight);
                    DrawItem(canvas, items[i], row, theme);
                }
                if (more is BarGeometry r)
                    canvas.Text(ChartRenderer.Fit(canvas, $"+{items.Count - rows.Count}", r.Width, FontSize, Bold),
                        r.X, r.Y, FontSize, TextColor ?? theme.Muted, Bold);
            });
        }
    }
}
