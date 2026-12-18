using System;
using System.Linq;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestTreeMap()
    {
        TestTreeMapNavigation();
        TestGroupBands();
        var tree = new TreeMapSeries
        {
            TileGap = 0,
            ShowGroupLabels = false,
            CornerRadius = 0,
            Items = new[]
            {
                ChartPoint.Tile("North/Retail", "A", 6),
                ChartPoint.Tile("North/Retail", "B", 3),
                ChartPoint.Tile("North/Online", "A", 1),
                ChartPoint.Tile("South", "A", 2),
                ChartPoint.Tile("South", "C", 0)
            }
        };
        var model = new ChartModel();
        model.Series.Add(tree);
        model.Legend.Visible = false;
        var renderer = new ChartRenderer();
        Probe Draw()
        {
            var probe = new Probe();
            renderer.Draw(probe, model, 800, 440);
            return probe;
        }

        var chart = Draw();
        var tiles = chart.Shapes.Select(s => s.Bounds).ToArray();
        var total = tiles.Sum(t => t.Width * t.Height);
        Check(tiles.Length == 4 && !renderer.CanZoom &&
            tiles.Select((t, i) => Math.Abs(t.Width * t.Height / total - tree.Items[i].Y!.Value / 12) < 1e-9).All(v => v),
            "Nested treemap areas and zero weights");
        Check(tiles.SelectMany((a, i) => tiles.Skip(i + 1).Select(b =>
            a.X + a.Width <= b.X + .001 || b.X + b.Width <= a.X + .001 ||
            a.Y + a.Height <= b.Y + .001 || b.Y + b.Height <= a.Y + .001)).All(v => v),
            "Treemap tiles do not overlap");
        var first = tiles[0];
        var x = first.X + first.Width / 2;
        var y = first.Y + first.Height / 2;
        Check(renderer.HitTest(x, y)?.Contains("North › Retail › A") == true &&
            renderer.SelectPointAt(x, y) && renderer.SelectedPoint?.Point.GroupPath == "North/Retail",
            "Treemap tooltip and selection disambiguate duplicate names");
        var design = new ChartDesign(model);
        var fields = design.Sections().SelectMany(p => p.Fields).ToArray();
        design.Edit(fields.Single(f => f.Key == "ShowPercentages"), "true");
        design.Edit(fields.Single(f => f.Key == "TileGap"), "4");
        design.UsePalette(ChartDesign.Palettes[1].Colors);
        design.Apply();
        var copy = (TreeMapSeries)ChartXml.Deserialize(ChartXml.Serialize(model)).Series[0];
        Check(copy.Items.SequenceEqual(tree.Items) && copy.TileGap == 4 && copy.ShowPercentages &&
            copy.Colors.SequenceEqual(tree.Colors) && Draw().Labels.Any(t => t.Contains("50%")),
            "Treemap design, percentages and nested XML");
        tree.Items = new[] { new ChartPoint("A", double.MaxValue), new ChartPoint("B", double.MaxValue) };
        Check(Draw().Shapes.Count == 2, "Flat treemap handles large weights");
        tree.Items = new[] { new ChartPoint("A", -1) };
        Check(Draw().Shapes.Count == 0 && renderer.HitTest(x, y) == null, "Reject negative weight and stale hits");
        tree.Items = new[] { new ChartPoint("A", 0), new ChartPoint("B", null) };
        Check(Draw().Shapes.Count == 0, "Empty treemap");
        model.Series.Add(new LineSeries());
        Check(Draw().Labels.Any(t => t.Contains("độc lập")), "Reject mixed treemap");
    }

    private static void TestTreeMapNavigation()
    {
        var tree = new TreeMapSeries
        {
            TileGap = 0,
            ShowGroupLabels = false,
            ShowPercentages = true,
            Items = new[]
            {
                ChartPoint.Tile("A/B", "P", 3),
                ChartPoint.Tile("A/B", "Q", 1),
                ChartPoint.Tile("A", "R", 4),
                ChartPoint.Tile("D", "S", 2)
            }
        };
        var model = new ChartModel();
        model.Series.Add(tree);
        model.Legend.Visible = false;
        Check(tree.Layout == TreeMapLayout.Squarified, "Default treemap layout");
        foreach (TreeMapLayout mode in Enum.GetValues(typeof(TreeMapLayout)))
        {
            var designer = new ChartDesign(model);
            var fields = designer.Sections().SelectMany(section => section.Fields).ToArray();
            designer.Edit(fields.Single(f => f.Key == "Layout"), mode.ToString());
            designer.Edit(fields.Single(f => f.Key == "DrillDownEnabled"), "true");
            designer.Apply();
            var copy = (TreeMapSeries)ChartXml.Deserialize(ChartXml.Serialize(model)).Series[0];
            Check(copy.Layout == mode && copy.DrillDownEnabled, $"Treemap designer and XML {mode}");
            var renderer = new ChartRenderer();
            Probe Draw()
            {
                var canvas = new Probe();
                renderer.Draw(canvas, model, 800, 440);
                return canvas;
            }

            void Click(BarGeometry box)
            {
                double x = box.X + box.Width / 2;
                double y = box.Y + box.Height / 2;
                Check(renderer.BeginDrag(x, y), $"Treemap click {mode}");
                renderer.EndDrag(x, y);
            }

            var root = Draw();
            var tiles = root.Shapes.Select(s => s.Bounds).ToArray();
            var total = tiles.Sum(b => b.Width * b.Height);
            Check(tiles.Length == 4 && tiles.Select((b, i) =>
                Math.Abs(b.Width * b.Height / total - tree.Items[i].Y!.Value / 10) < .00001).All(v => v),
                $"Treemap area {mode}");
            if (mode == TreeMapLayout.Horizontal)
            {
                Check(tiles[3].Y > tiles[0].Y && tiles[2].Y < tiles[0].Y && tiles.All(t => t.X == tiles[0].X),
                    "Horizontal rows stay horizontal at every depth");
            }
            else if (mode == TreeMapLayout.Vertical)
            {
                Check(tiles[3].X > tiles[0].X && tiles[2].X < tiles[0].X && tiles.All(t => t.Y == tiles[0].Y),
                    "Vertical columns stay vertical at every depth");
            }

            Click(tiles[0]);
            var group = Draw();
            bool HasLabel(Probe probe, string name) =>
                probe.Labels.Any(t => t == name || t.StartsWith(name + " ", StringComparison.Ordinal));
            Check(renderer.TreeMapPath == "A" && group.Labels.Contains("A") &&
                HasLabel(group, "R") && !HasLabel(group, "S"), "Drill one level");
            Click(group.Shapes[1].Bounds);
            tree.Items = tree.Items.ToArray();
            renderer.InvalidateModel(model);
            var nested = Draw();
            Check(renderer.TreeMapPath == "A/B" && nested.Labels.Any(t => t.Contains("75%")) &&
                !HasLabel(nested, "R"), "Nested drill and relative percentages after data update");
            Click(nested.Shapes[1].Bounds);
            Check(renderer.SelectedPoint?.Point.Category == "P", "Leaf selection");
            Click(nested.Shapes[0].Bounds);
            Check(renderer.TreeMapPath == "A" && renderer.SelectedPoint == null, "Drill up via back button");
            Draw();
            Check(renderer.Execute(ChartCommand.Next) && renderer.Execute(ChartCommand.DrillDown) &&
                renderer.TreeMapPath == "A/B" && renderer.Execute(ChartCommand.DrillUp) &&
                renderer.ResetView() && renderer.TreeMapPath == "", "Keyboard navigation");
            tree.DrillDownEnabled = false;
            Click(Draw().Shapes[0].Bounds);
            Check(renderer.TreeMapPath == "" && renderer.SelectedPoint != null, "Drilldown can be disabled");
        }
    }

    private static void TestGroupBands()
    {
        var tree = new TreeMapSeries
        {
            TileGap = 0,
            Items = new[]
            {
                ChartPoint.Tile("Small", "S", 2),
                ChartPoint.Tile("Big/Sub", "A", 4),
                ChartPoint.Tile("Big/Sub", "B", 3),
                ChartPoint.Tile("Big", "C", 6)
            }
        };
        var model = new ChartModel();
        model.Series.Add(tree);
        foreach (TreeMapLayout mode in Enum.GetValues(typeof(TreeMapLayout)))
        {
            tree.Layout = mode;
            var renderer = new ChartRenderer();
            var probe = new Probe();
            renderer.Draw(probe, model, 800, 440);
            var big = probe.Shapes[4].Bounds;
            var c = probe.Shapes[3].Bounds;
            var a = probe.Shapes[1].Bounds;
            Check(probe.Labels.Count(t => t == "Big") == 1 && probe.Labels.Contains("Small") &&
                big.X == 14 && big.Y == 18, $"Largest group first and inline titles {mode}");
            Check(mode == TreeMapLayout.Horizontal
                ? c.X == big.X + big.Width && c.Y == big.Y && c.Y < a.Y
                : c.Y == big.Y + big.Height && c.X == big.X && (c.Y < a.Y || c.X < a.X),
                $"Largest leaf first across subgroups {mode}");
            var x = big.X + big.Width / 2;
            var y = big.Y + big.Height / 2;
            Check(renderer.BeginDrag(x, y), "Group header accepts clicks");
            renderer.EndDrag(x, y);
            Check(renderer.TreeMapPath == "Big", $"Header drilldown {mode}");
        }

        var design = new ChartDesign(model);
        var field = design.Sections().SelectMany(p => p.Fields).Single(f => f.Key == "ShowGroupLabels");
        design.Edit(field, "false");
        design.Apply();
        var restored = (TreeMapSeries)ChartXml.Deserialize(ChartXml.Serialize(model)).Series[0];
        Check(!restored.ShowGroupLabels, "Group label setting survives XML");
    }
}
