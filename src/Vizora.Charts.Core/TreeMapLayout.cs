using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

// Allocate group rectangles first, then partition each group in its own coordinate space.
internal sealed class TreeMapLayoutEngine
{
    internal sealed class Node
    {
        internal readonly string Name;
        internal ChartPoint? Point;
        internal readonly List<Node> Children = new();
        internal double Weight;
        internal int Color;
        internal BarGeometry Bounds;
        internal BarGeometry Header;
        internal int InputOrder;

        internal Node(string name)
        {
            Name = name;
        }
    }

    internal readonly Node Root = new("");
    internal readonly List<(ChartPoint Point, Node Tile)> Leaves = new();

    internal string? Build(TreeMapSeries series)
    {
        var nodes = new Dictionary<(Node Parent, string Name), Node>();
        var peak = series.Items.Select(p => p.Y ?? 0).DefaultIfEmpty().Max();
        foreach (var point in series.Items)
        {
            if (point.Kind != AxisKind.Category || point.Row != null || point.Target != null ||
                point.Open != null || string.IsNullOrWhiteSpace(point.Category) || point.Y < 0)
            {
                return "Treemap cần tên và giá trị không âm cho mỗi ô";
            }

            if (point.Y is not double value || value == 0)
            {
                continue;
            }

            // Normalizing before summation keeps finite weights even for very large values.
            var weight = value / peak;
            if (weight == 0)
            {
                continue;
            }

            Root.Weight += weight;
            var parent = Root;
            if (point.GroupPath != null)
            {
                foreach (var name in point.GroupPath.Split('/'))
                {
                    if (!nodes.TryGetValue((parent, name), out var node))
                    {
                        node = new Node(name);
                        nodes.Add((parent, name), node);
                        parent.Children.Add(node);
                    }
                    else if (node.Children.Count == 0)
                    {
                        return "Tên ô Treemap trùng tên nhóm";
                    }

                    node.Weight += weight;
                    parent = node;
                }
            }

            var key = (parent, point.Category!);
            if (nodes.ContainsKey(key))
            {
                return "Tên ô phải duy nhất trong mỗi nhóm Treemap";
            }

            var leaf = new Node(point.Category!)
            {
                Point = point,
                InputOrder = Leaves.Count,
                Weight = weight
            };
            nodes.Add(key, leaf);
            parent.Children.Add(leaf);
            Leaves.Add((point, leaf));
        }

        return Leaves.Count == 0 ? "Chưa có giá trị dương cho Treemap" : null;
    }

    // Display only the current level of groups. Each leaf retains its full
    // path for navigation, but deeper branches do not constrain the sort order.
    internal static void PrepareLevel(Node level, TreeMapSeries series, ChartTheme theme)
    {
        var pending = new Stack<Node>();
        var leaves = new List<Node>();
        for (int i = 0; i < level.Children.Count; i++)
        {
            var group = level.Children[i];
            var color = series.GroupColor(i, theme);
            group.Color = color;
            if (group.Point is ChartPoint direct)
            {
                group.Color = series.TileColor(direct, color, 0);
                continue;
            }

            leaves.Clear();
            pending.Push(group);
            while (pending.Count > 0)
            {
                var node = pending.Pop();
                if (node.Point.HasValue)
                {
                    leaves.Add(node);
                }

                for (int j = node.Children.Count - 1; j >= 0; j--)
                {
                    pending.Push(node.Children[j]);
                }
            }

            group.Children.Clear();
            group.Children.AddRange(leaves.OrderByDescending(n => n.Weight).ThenBy(n => n.InputOrder));
            for (int j = 0; j < group.Children.Count; j++)
            {
                var tile = group.Children[j];
                tile.Color = series.TileColor(tile.Point!.Value, color, j);
            }
        }

        var sorted = level.Children.OrderByDescending(n => n.Weight).ToArray();
        level.Children.Clear();
        level.Children.AddRange(sorted);
    }

    internal Node FindLevel(ref string path)
    {
        var current = Root;
        if (path.Length == 0)
        {
            return current;
        }

        int matched = 0;
        foreach (var part in path.Split('/'))
        {
            var child = current.Children.FirstOrDefault(n => n.Name == part && n.Children.Count > 0);
            if (child == null)
            {
                path = path.Substring(0, Math.Max(0, matched - 1));
                break;
            }

            current = child;
            matched += part.Length + 1;
        }

        return current;
    }

    internal static void Arrange(Node root, BarGeometry plot, TreeMapLayout layout, double headerSize)
    {
        root.Bounds = plot;
        Place(root, plot);
        foreach (var group in root.Children)
        {
            if (group.Children.Count == 0)
            {
                continue;
            }

            var box = group.Bounds;
            bool left = layout == TreeMapLayout.Horizontal;
            double extent = left ? box.Width : box.Height;
            double inset = Math.Min(headerSize, extent * .35);
            if (inset < 14)
            {
                inset = 0;
            }

            group.Header = left
                ? new BarGeometry(box.X, box.Y, inset, box.Height)
                : new BarGeometry(box.X, box.Y, box.Width, inset);
            var content = left
                ? new BarGeometry(box.X + inset, box.Y, box.Width - inset, box.Height)
                : new BarGeometry(box.X, box.Y + inset, box.Width, box.Height - inset);
            Place(group, content);
        }

        void Place(Node parent, BarGeometry box)
        {
            if (layout == TreeMapLayout.Squarified)
            {
                Partition(parent, box);
            }
            else
            {
                Slice(parent, box, layout == TreeMapLayout.Horizontal);
            }
        }
    }

    private static void Slice(Node parent, BarGeometry box, bool horizontal)
    {
        double length = horizontal ? box.Height : box.Width;
        double weight = 0;
        double offset = 0;
        for (int i = 0; i < parent.Children.Count; i++)
        {
            var child = parent.Children[i];
            weight += child.Weight;
            var end = i == parent.Children.Count - 1 ? length : Math.Min(length, weight / parent.Weight * length);
            child.Bounds = horizontal
                ? new BarGeometry(box.X, box.Y + offset, box.Width, end - offset)
                : new BarGeometry(box.X + offset, box.Y, end - offset, box.Height);
            offset = end;
        }
    }

    // Squarified treemap: grow a strip along the shorter side while its worst
    // aspect ratio improves. Input order breaks ties and remains the drawing order.
    private static void Partition(Node parent, BarGeometry box)
    {
        var items = parent.Children;
        double x = box.X, y = box.Y, w = box.Width, h = box.Height;
        int first = 0;
        while (first < items.Count && w > 0 && h > 0)
        {
            bool vertical = w >= h;
            double side = Math.Min(w, h);
            double Area(int i) => items[i].Weight / parent.Weight * box.Width * box.Height;
            var largest = Area(first);
            if (largest <= 0)
            {
                break;
            }

            double Score(double area, double smallest)
            {
                double thickness = area / side;
                return Math.Max(largest / thickness / thickness, thickness * thickness / smallest);
            }

            double sum = largest;
            double worst = Score(sum, largest);
            int end = first + 1;
            while (end < items.Count)
            {
                double next = Area(end);
                if (next <= 0 || Score(sum + next, next) > worst)
                {
                    break;
                }

                sum += next;
                worst = Score(sum, next);
                end++;
            }

            double extent = Math.Max(w, h);
            double strip = end == items.Count ? extent : Math.Min(extent, sum / side);
            double offset = 0;
            for (int i = first; i < end; i++)
            {
                double length = i == end - 1 ? side - offset : Math.Min(side - offset, Area(i) / sum * side);
                items[i].Bounds = vertical
                    ? new BarGeometry(x, y + offset, strip, length)
                    : new BarGeometry(x + offset, y, length, strip);
                offset += length;
            }

            if (vertical)
            {
                x += strip;
                w -= strip;
            }
            else
            {
                y += strip;
                h -= strip;
            }

            first = end;
        }
    }
}
