using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public sealed partial class ChartRenderer
{
    private void DrawSankey(IChartCanvas canvas, ChartModel model, double width, double height, Action<string> message)
    {
        if (model.Series.Count != 1 || model.Series[0] is not SankeySeries series || series.Axis != ValueAxis.Primary)
        {
            message(model.Localization[ChartTextKey.SankeySeries]);
            return;
        }

        if (canvas is not IPolygonCanvas polygons)
        {
            message(model.Localization[ChartTextKey.SankeyCanvas]);
            return;
        }

        var graph = new SankeyLayout();
        var error = graph.Build(series, theme);
        if (error != null)
        {
            message(model.Localization[error.Value]);
            return;
        }

        var sources = graph.Nodes.Where(n => n.In.Count == 0)
            .Select((n, i) => new LegendItem(n.Name, n.Color, i)).ToArray();
        var area = Header(canvas, model, width, height, sources);
        var size = (canvas as IChartTextDefaults)?.FontSize ?? 12;
        var bold = (canvas as IChartTextDefaults)?.Bold ?? false;
        var last = graph.Nodes.Max(n => n.Level);
        string Format(double value) => model.FormatSeriesValue(value, series);
        string Label(SankeyLayout.Node node)
        {
            var name = series.ShowLabels ? node.Name : "";
            var value = series.ShowValues ? Format(node.Weight) : "";
            return (name + "  " + value).Trim();
        }

        double Gutter(int level) => Math.Min(area.Width * .22, graph.Nodes.Where(n => n.Level == level)
            .Max(n => canvas.Measure(Label(n), size, bold)) + 10);
        var left = Gutter(0);
        var right = Gutter(last);
        plot = new BarGeometry(area.X + left + 12, area.Y + 14,
            area.Width - left - right - 24, area.Height - 32);
        margin = 0;
        if (!graph.Arrange(series, plot))
        {
            plot = default;
            message(model.Localization[ChartTextKey.InsufficientSpace]);
            return;
        }

        var motion = canvas as ISeriesMotionCanvas;
        motion?.Begin(series, plot, 0);
        foreach (var edge in graph.Links)
        {
            var outline = edge.Outline();
            var tooltip = $"{edge.From.Name} → {edge.To.Name}   ·   {Format(edge.Point.Y!.Value)}";
            var mid = outline[(outline.Length / 2 - 1) / 2];
            var bounds = new BarGeometry(mid.X, mid.Y, 0, edge.Thickness);
            var hit = new Hit(series, edge.Point, bounds, (x, y) =>
                InsideRibbon(outline, edge.Thickness, x, y) ? tooltip : null);
            hit.Highlight = (overlay, t) =>
            {
                if (overlay is IPolygonCanvas layer)
                {
                    series.DrawLink(layer, edge.Point, outline, edge.From.Color, (byte)(145 * t));
                }
            };
            hits.Add(hit);
            series.DrawLink(polygons, edge.Point, outline, edge.From.Color,
                Matches(hit) ? (byte)230 : series.LinkOpacity);
        }

        foreach (var node in graph.Nodes)
        {
            var bounds = new BarGeometry(node.X, node.Y, graph.Width, node.Height);
            var point = new ChartPoint(node.Name, node.Weight);
            var tooltip = node.Name;
            var incomingText = Format(node.Incoming);
            var outgoingText = Format(node.Outgoing);
            if (incomingText.Length > 0)
            {
                tooltip += "   ·   " + model.Localization.Format(ChartTextKey.Incoming, incomingText);
            }
            if (outgoingText.Length > 0)
            {
                tooltip += "   ·   " + model.Localization.Format(ChartTextKey.Outgoing, outgoingText);
            }
            var hit = new Hit(series, point, bounds, (x, y) => bounds.Contains(x, y) ? tooltip : null);
            hit.Highlight = (overlay, t) =>
            {
                overlay.Opacity = .35 * t;
                overlay.Fill(node.X - 3 * t, node.Y - 3 * t, graph.Width + 6 * t, node.Height + 6 * t, 2, node.Color);
            };
            hits.Add(hit);
            if (Matches(hit))
            {
                canvas.Fill(node.X - 2, node.Y - 2, graph.Width + 4, node.Height + 4, 3, Ink);
            }

            series.DrawNode(canvas, node.Name, bounds, node.Color);
        }

        motion?.End();
        var bottoms = new Dictionary<int, double>();
        foreach (var node in graph.Nodes.OrderBy(n => n.Y))
        {
            var text = Label(node);
            var y = node.Y + node.Height / 2 - size * .7;
            if (text.Length == 0 || bottoms.TryGetValue(node.Level, out var bottom) && y < bottom)
            {
                continue;
            }

            var middle = node.Level > 0 && node.Level < last;
            var room = middle ? (plot.Width - graph.Width) / last - graph.Width - 18
                : (node.Level == 0 ? left : right) - 7;
            if (room < size)
            {
                continue;
            }

            text = Fit(canvas, text, room, size, bold);
            var w = canvas.Measure(text, size, bold);
            var x = node.Level == 0 ? node.X - w - 7 : node.X + graph.Width + 7;
            series.DrawLabel(canvas, new ChartPoint(node.Name, node.Weight), text, x, y, size,
                Ink, bold, middle ? theme.Background : null);
            bottoms[node.Level] = y + size * 1.5 + 2;
        }
    }

    private static bool InsideRibbon((double X, double Y)[] outline, double thickness, double x, double y)
    {
        var hi = outline.Length / 2 - 1;
        if (x < outline[0].X || x > outline[hi].X)
        {
            return false;
        }

        var lo = 0;
        while (hi - lo > 1)
        {
            var mid = (lo + hi) / 2;
            if (outline[mid].X <= x)
            {
                lo = mid;
            }
            else
            {
                hi = mid;
            }
        }

        var a = outline[lo];
        var b = outline[hi];
        var top = a.Y + (b.Y - a.Y) * (x - a.X) / (b.X - a.X);
        return y >= top && y <= top + thickness;
    }
}
