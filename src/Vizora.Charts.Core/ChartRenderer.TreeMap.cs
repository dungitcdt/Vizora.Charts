using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public sealed partial class ChartRenderer
{
    private string treePath = "";
    private TreeMapSeries? treeSeries;
    private BarGeometry? treeBack;
    public string TreeMapPath => treePath;

    public bool DrillUp()
    {
        if (treePath.Length == 0 && cachedModel?.DrillUp() == true)
        {
            return true;
        }
        if (treePath.Length == 0)
        {
            return false;
        }

        var slash = treePath.LastIndexOf('/');
        return ChangeLevel(slash < 0 ? "" : treePath.Substring(0, slash));
    }

    private bool OpenGroup(string? path)
    {
        if (treeSeries?.DrillDownEnabled != true || path == null)
        {
            return false;
        }

        var prefix = treePath.Length == 0 ? "" : treePath + "/";
        if (!path.StartsWith(prefix, StringComparison.Ordinal))
        {
            return false;
        }

        var slash = path.IndexOf('/', prefix.Length);
        return ChangeLevel(slash < 0 ? path : path.Substring(0, slash));
    }

    private bool ChangeLevel(string path)
    {
        treePath = path;
        treeBack = null;
        hits.Clear();
        plot = default;
        ResetHover();
        ClearSelection();
        ViewChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private double DrawTreeNavigation(ChartLocalization localization, IChartCanvas canvas, BarGeometry area, double size)
    {
        if (treePath.Length == 0)
        {
            return 0;
        }

        var back = localization[ChartTextKey.TreeMapBack];
        var height = Math.Ceiling(size * 1.5) + 10;
        var width = Math.Min(canvas.Measure(back, size, true) + 22, area.Width - 28);
        var button = new BarGeometry(area.X + 14, area.Y, width, height, 4);
        treeBack = button;
        canvas.Fill(button.X, button.Y, width, height, 4, theme.Highlight);
        canvas.Text(Fit(canvas, back, width - 18, size, true), button.X + 9, button.Y + 5, size, Ink, true);
        var room = area.Width - width - 40;
        if (room > size * 2)
        {
            var path = treePath.Replace("/", "  ›  ");
            if (canvas.Measure(path, size, true) > room)
            {
                path = "… › " + treePath.Substring(treePath.LastIndexOf('/') + 1);
            }

            canvas.Text(Fit(canvas, path, room, size, true), button.X + width + 12, button.Y + 5, size, Ink, true);
        }

        return height + 4;
    }

    private void DrawTreeMap(IChartCanvas canvas, ChartModel model, double width, double height, Action<string> message)
    {
        if (model.Series.Count != 1 || model.Series[0] is not TreeMapSeries series || series.Axis != ValueAxis.Primary)
        {
            message(model.Localization[ChartTextKey.TreeMapSeries]);
            return;
        }

        treeSeries = series;
        var layout = new TreeMapLayoutEngine();
        var error = layout.Build(series);
        if (error != null)
        {
            treePath = "";
            message(model.Localization[error.Value]);
            return;
        }

        var level = layout.FindLevel(ref treePath);
        TreeMapLayoutEngine.PrepareLevel(level, series, theme);
        var automatic = series.ShowGroupLabels && model.Legend.Position == LegendPosition.Auto;
        var entries = level.Children.Where(n => !automatic || n.Point.HasValue)
            .Select((n, i) => new LegendItem(n.Name, n.Color, i)).ToArray();
        var area = Header(canvas, model, width, height, entries);
        if (area.Width <= 30 || area.Height <= 24)
        {
            return;
        }

        var size = (canvas as IChartTextDefaults)?.FontSize ?? 12;
        var nav = DrawTreeNavigation(model.Localization, canvas, area, size);
        if (area.Height <= nav + 20)
        {
            return;
        }

        plot = new BarGeometry(area.X + 14, area.Y + nav + 6, area.Width - 28, area.Height - nav - 20);
        margin = 0;
        var headerSize = series.Layout == TreeMapLayout.Horizontal
            ? Math.Min(plot.Width * .24, level.Children.Max(n => canvas.Measure(n.Name, size, true)) + 20)
            : size * 1.5 + 10;
        TreeMapLayoutEngine.Arrange(level, plot, series.Layout, series.ShowGroupLabels ? headerSize : 0);
        var motion = canvas as ISeriesMotionCanvas;
        motion?.Begin(series, plot, 0);
        foreach (var (point, tile) in layout.Leaves)
        {
            var b = tile.Bounds;
            if (b.Width < .5 || b.Height < .5)
            {
                continue;
            }

            var gap = Math.Min(series.TileGap, Math.Min(b.Width, b.Height) * .12);
            var bounds = new BarGeometry(b.X + gap / 2, b.Y + gap / 2, b.Width - gap, b.Height - gap, series.CornerRadius);
            var tileColor = series.GetPointColor(point, tile.Color);
            series.DrawTile(canvas, point, bounds, tileColor);

            var label = model.LabelFormatter?.Invoke(point) ?? tile.Name;
            var amount = point.Y!.Value;
            var value = model.FormatSeriesValue(amount, series);
            var percent = (tile.Weight / level.Weight * 100).ToString("0.#") + "%";
            var path = point.GroupPath == null ? label : point.GroupPath.Replace("/", " › ") + " › " + label;
            var tooltip = $"{path}   ·   {value}   ·   {percent}";
            hits.Add(new Hit(series, point, bounds, (x, y) => bounds.Contains(x, y) ? tooltip : null)
            {
                DrillPath = point.GroupPath
            });

            var detail = series.ShowValues ? value : "";
            if (series.ShowPercentages)
            {
                detail = detail.Length == 0 ? percent : $"{detail}  ·  {percent}";
            }

            DrawTileText(canvas, series, point, bounds, size, CellInk(tileColor), series.ShowLabels ? label : "", detail,
                series.Layout == TreeMapLayout.Horizontal);
        }

        foreach (var group in level.Children)
        {
            var b = group.Header;
            if (b.Width < 2 || b.Height < 2)
            {
                continue;
            }

            var gap = Math.Min(series.TileGap, Math.Min(b.Width, b.Height) * .35);
            var bounds = new BarGeometry(b.X + gap / 2, b.Y + gap / 2, b.Width - gap, b.Height - gap, series.CornerRadius);
            var color = HeatMapSeries.Blend(group.Color, 0xffffff, .28);
            canvas.Fill(bounds.X, bounds.Y, bounds.Width, bounds.Height, bounds.Radius, color);
            var text = Fit(canvas, group.Name, bounds.Width - 6, size, true);
            var length = canvas.Measure(text, size, true);
            if (length <= bounds.Width && size * 1.35 <= bounds.Height)
            {
                series.DrawLabel(canvas, new ChartPoint(group.Name, null), text,
                    bounds.X + (bounds.Width - length) / 2,
                    bounds.Y + (bounds.Height - size * 1.4) / 2, size, CellInk(color), true);
            }

            var path = treePath.Length == 0 ? group.Name : treePath + "/" + group.Name;
            var tip = $"{group.Name}   ·   {group.Weight / level.Weight * 100:0.#}%";
            hits.Add(new Hit(series, null, bounds, (x, y) => bounds.Contains(x, y) ? tip : null)
            {
                DrillPath = path
            });
        }

        motion?.End();
        DrawSelection(canvas);
    }

    private static void DrawTileText(IChartCanvas canvas, TreeMapSeries series, ChartPoint point,
        BarGeometry bounds, double size,
        int color, string label, string detail, bool horizontal)
    {
        var room = bounds.Width - Math.Min(12, bounds.Width * .14);
        var font = Math.Min(size, bounds.Height / 1.4);
        if (room < font || font < Math.Min(9, size))
        {
            return;
        }

        if ((horizontal || bounds.Height < size * 3.6) && label.Length > 0)
        {
            var single = label + "    " + detail;
            if (detail.Length > 0 && canvas.Measure(single, font, true) <= room)
            {
                label = single;
            }

            detail = "";
        }

        if (canvas.Measure(detail, size, false) > room)
        {
            detail = "";
        }

        if (!horizontal && bounds.Height >= size * 4 && canvas.Measure(label, size * 1.25, true) <= room)
        {
            font = Math.Min(size * 1.25, Math.Max(size, Math.Min(room, bounds.Height) / 8));
        }
        else if (!label.Contains(" ") && canvas.Measure(label, font, true) > room)
        {
            font = Math.Max(Math.Min(font, 9), font * room / canvas.Measure(label, font, true) * .98);
        }

        var lineHeight = font * 1.4;
        var detailHeight = detail.Length == 0 ? 0 : size * 1.5;
        var capacity = (int)Math.Floor((bounds.Height - detailHeight) / lineHeight + .0001);
        var lines = WrapTileText(canvas, label, room, font, capacity);
        var y = bounds.Y + (bounds.Height - lines.Count * lineHeight - detailHeight) / 2;
        foreach (var line in lines)
        {
            var x = bounds.X + (bounds.Width - canvas.Measure(line, font, true)) / 2;
            series.DrawLabel(canvas, point, line, x, y, font, color, true);
            y += lineHeight;
        }

        if (detail.Length > 0)
        {
            var x = bounds.X + (bounds.Width - canvas.Measure(detail, size, false)) / 2;
            series.DrawLabel(canvas, point, detail, x, y, size, color, false);
        }
    }

    private static List<string> WrapTileText(IChartCanvas canvas, string text, double room, double font, int capacity)
    {
        var lines = new List<string>();
        while (text.Length > 0 && lines.Count < capacity)
        {
            if (canvas.Measure(text, font, true) <= room)
            {
                lines.Add(text);
                break;
            }

            if (lines.Count + 1 == capacity)
            {
                var last = Fit(canvas, text, room, font, true);
                if (canvas.Measure(last, font, true) <= room)
                {
                    lines.Add(last);
                }
                break;
            }

            // Prefer whole words, but allow very narrow columns to wrap a single word.
            var end = 0;
            var space = 0;
            var elements = System.Globalization.StringInfo.GetTextElementEnumerator(text);
            while (elements.MoveNext())
            {
                if (text[elements.ElementIndex] == ' ')
                {
                    space = elements.ElementIndex;
                }

                var next = elements.ElementIndex + elements.GetTextElement().Length;
                if (canvas.Measure(text.Substring(0, next), font, true) > room)
                {
                    break;
                }

                end = next;
            }

            var split = space > 0 ? space : end;
            if (split == 0)
            {
                break;
            }

            lines.Add(text.Substring(0, split).TrimEnd());
            text = text.Substring(split).TrimStart();
        }

        return lines;
    }
}
