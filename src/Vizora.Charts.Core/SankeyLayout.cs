using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

internal sealed class SankeyLayout
{
    internal sealed class Node
    {
        internal readonly string Name;
        internal readonly List<Link> In = new();
        internal readonly List<Link> Out = new();
        internal int Level, Pending, Order, Color;
        internal double Incoming, Outgoing, X, Y, Height;
        internal double Weight => Math.Max(Incoming, Outgoing);

        internal Node(string name)
        {
            Name = name;
        }
    }

    internal sealed class Link
    {
        internal readonly Node From, To;
        internal ChartPoint Point;
        internal readonly List<(double X, double Y)> Stops = new();
        internal double Start, End, Thickness;

        internal Link(Node from, Node to, ChartPoint point)
        {
            From = from;
            To = to;
            Point = point;
        }

        internal (double X, double Y)[] Outline()
        {
            var top = new List<(double X, double Y)>();
            for (int i = 1; i < Stops.Count; i++)
            {
                var a = Stops[i - 1];
                var b = Stops[i];
                int steps = i % 2 == 0 ? 1 : 36;
                for (int j = i == 1 ? 0 : 1; j <= steps; j++)
                {
                    var t = (double)j / steps;
                    top.Add((a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t * t * (3 - 2 * t)));
                }
            }

            return top.Concat(top.AsEnumerable().Reverse().Select(p => (p.X, p.Y + Thickness))).ToArray();
        }
    }

    internal readonly List<Link> Links = new();
    internal readonly List<Node> Nodes = new();
    private List<Node>[] layers = Array.Empty<List<Node>>();

    internal double Width
    {
        get;
        private set;
    }

    internal string? Build(SankeySeries series, ChartTheme theme)
    {
        var map = new Dictionary<string, Node>(StringComparer.Ordinal);

        var pairs = new Dictionary<(Node, Node), Link>();
        foreach (var point in series.Items)
        {
            if (point.Source == null || point.Target == null || !point.Y.HasValue)
            {
                return "Sankey cần nguồn, đích và giá trị của mỗi luồng";
            }

            if (point.Y == 0)
            {
                continue;
            }

            var from = Get(point.Source);
            var to = Get(point.Target);
            from.Outgoing += point.Y.Value;
            to.Incoming += point.Y.Value;

            if (double.IsInfinity(from.Outgoing) || double.IsInfinity(to.Incoming))
            {
                return "Tổng giá trị Sankey quá lớn";
            }

            if (pairs.TryGetValue((from, to), out var existing))
            {
                existing.Point = new ChartPoint(from.Name, to.Name, existing.Point.Y!.Value + point.Y.Value);
                continue;
            }

            var edge = new Link(from, to, point);
            pairs.Add((from, to), edge);
            Links.Add(edge);
            from.Out.Add(edge);
            to.In.Add(edge);
            to.Pending++;
        }

        if (Links.Count == 0)
        {
            return "Chưa có luồng dữ liệu";
        }

        // Longest paths in topological order place every destination after its sources.
        var ready = new Queue<Node>(Nodes.Where(n => n.Pending == 0));
        while (ready.Count > 0)
        {
            var node = ready.Dequeue();
            foreach (var link in node.Out)
            {
                var next = link.To;
                next.Level = Math.Max(next.Level, node.Level + 1);

                if (--next.Pending == 0)
                {
                    ready.Enqueue(next);
                }
            }
        }

        if (Nodes.Any(n => n.Pending != 0))
        {
            return "Sankey không hỗ trợ luồng có vòng lặp";
        }

        layers = Nodes.GroupBy(n => n.Level).OrderBy(g => g.Key).Select(g => g.ToList()).ToArray();
        int index = 0;
        foreach (var layer in layers)
        {
            // Use the mean upstream position to reduce crossings, retaining ties in input order.
            var sorted = layer.OrderBy(n => n.In.Count == 0 ? 0 : n.In.Average(e => e.From.Order)).ToList();
            layer.Clear();
            layer.AddRange(sorted);
            for (int i = 0; i < layer.Count; i++)
            {
                layer[i].Order = i;
                layer[i].Color = series.NodeColor(index++, theme);
            }
        }

        return null;

        Node Get(string name)
        {
            if (!map.TryGetValue(name, out var node))
            {
                node = new Node(name);
                map.Add(name, node);
                Nodes.Add(node);
            }

            return node;
        }
    }

    internal bool Arrange(SankeySeries series, BarGeometry plot)
    {
        if (plot.Height < 12 || plot.Width < layers.Length * 8)
        {
            return false;
        }

        Width = Math.Min(series.NodeWidth, plot.Width / layers.Length * .45);
        var step = (plot.Width - Width) / (layers.Length - 1);
        // Reserve lanes below intermediate nodes for links that skip levels.
        var lanes = layers.Select(_ => new List<Link>()).ToArray();
        foreach (var edge in Links)
        {
            for (int i = edge.From.Level + 1; i < edge.To.Level; i++)
            {
                lanes[i].Add(edge);
            }
        }

        var sums = layers.Select((layer, i) => layer.Sum(n => n.Weight) + lanes[i].Sum(e => e.Point.Y!.Value)).ToArray();
        var gaps = layers.Select((layer, i) => layer.Count - 1 + (lanes[i].Count > 0 ? 1 : 0)).ToArray();
        var gap = Math.Min(series.NodeGap, plot.Height * .4 / Math.Max(1, gaps.Max()));
        var peak = sums.Max();
        if (double.IsInfinity(peak))
        {
            return false;
        }

        double height = layers.Select((_, i) => (plot.Height - gap * gaps[i]) / (sums[i] / peak)).Min();
        double Scale(double value) => value / peak * height;
        foreach (var edge in Links)
        {
            edge.Thickness = Scale(edge.Point.Y!.Value);
        }

        for (int i = 0; i < layers.Length; i++)
        {
            var x = plot.X + step * i;
            var y = plot.Y + (plot.Height - Scale(sums[i]) - gap * gaps[i]) / 2;
            foreach (var node in layers[i])
            {
                node.X = x;
                node.Y = y;
                node.Height = Scale(node.Weight);
                double start = y + Scale(node.Weight - node.Outgoing) / 2;
                double end = y + Scale(node.Weight - node.Incoming) / 2;
                foreach (var edge in node.Out.OrderBy(e => e.To.Level).ThenBy(e => e.To.Order))
                {
                    edge.Start = start;
                    start += edge.Thickness;
                }

                foreach (var edge in node.In.OrderByDescending(e => e.From.Level).ThenBy(e => e.From.Order))
                {
                    edge.End = end;
                    end += edge.Thickness;
                }

                y += node.Height + gap;
            }

            foreach (var edge in lanes[i])
            {
                edge.Stops.Add((x, y));
                edge.Stops.Add((x + Width, y));
                y += edge.Thickness;
            }
        }

        foreach (var edge in Links)
        {
            edge.Stops.Insert(0, (edge.From.X + Width, edge.Start));
            edge.Stops.Add((edge.To.X, edge.End));
        }

        return true;
    }
}