using System;
using System.Linq;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestSankey()
    {
        var model = new ChartModel();
        model.Legend.Visible = false;
        var series = new SankeySeries
        {
            Items = new[]
            {
                new ChartPoint("A", "B", 3),
                new ChartPoint("A", "B", 1),
                new ChartPoint("A", "C", 2),
                new ChartPoint("B", "C", 4),
                new ChartPoint("C", "D", 0)
            }
        };
        model.Series.Add(series);
        var renderer = new ChartRenderer();
        Probe Draw()
        {
            var canvas = new Probe();
            renderer.Draw(canvas, model, 800, 420);
            return canvas;
        }

        var chart = Draw();
        Check(!renderer.CanZoom && chart.Polygons.Count == 3 && chart.Labels.Any(t => t.Contains("C  6")),
            "Sankey merges parallel links and ignores zero flow");
        var direct = chart.Polygons[0];
        var bypass = chart.Polygons[1];
        double Thickness((double X, double Y)[] ribbon) => ribbon.Last().Y - ribbon[0].Y;
        Check(Math.Abs(Thickness(direct) - 2 * Thickness(bypass)) < .001, "Sankey common scale");
        var middle = bypass[bypass.Length / 4];
        var x = middle.X + 1;
        var y = middle.Y + Thickness(bypass) / 2;
        Check(renderer.HitTest(x, y)?.Contains("A → C") == true && renderer.SelectPointAt(x, y) &&
            renderer.SelectedPoint?.Point.Target == "C", "Sankey bypass clears intermediate node");
        Check(renderer.HoverAt(x, y, 0, 160)?.Contains("A → C") == true, "Sankey link hover");
        var design = new ChartDesign(model);
        design.UsePalette(ChartDesign.Palettes[1].Colors);
        var fields = design.Sections().SelectMany(page => page.Fields).ToArray();
        design.Edit(fields.Single(f => f.Key == "NodeWidth"), "21");
        design.Edit(fields.Single(f => f.Key == "ShowValues"), "false");
        design.Apply();
        Check(series.NodeWidth == 21 && !series.ShowValues && series.Colors[0] == 0x075985 &&
            series.Items.Count == 5, "Sankey designer and XML settings retain data");
        series.Items = new[] { new ChartPoint("A", "B", 1), new ChartPoint("B", "A", 2) };
        Check(Draw().Labels.Any(t => t.Contains("vòng lặp")) && renderer.HitTest(x, y) == null,
            "Sankey rejects cycles without stale hits");
        series.Items = Array.Empty<ChartPoint>();
        Check(Draw().Polygons.Count == 0, "Empty Sankey");
        model.Series.Add(new LineSeries());
        Check(Draw().Labels.Any(t => t.Contains("độc lập")), "Sankey rejects mixed series");
    }
}
