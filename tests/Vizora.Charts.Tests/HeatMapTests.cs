using System;
using System.Linq;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestHeatMap()
    {
        var model = new ChartModel();
        model.Legend.Visible = false;
        var heat = new HeatMapSeries
        {
            Items = new[]
            {
                ChartPoint.Cell("08h", "Monday", -10),
                ChartPoint.Cell("09h", "Monday", 0),
                ChartPoint.Cell("08h", "Tuesday", null),
                ChartPoint.Cell("09h", "Tuesday", 10)
            }
        };
        model.Series.Add(heat);
        var renderer = new ChartRenderer();
        Probe Draw()
        {
            var probe = new Probe();
            renderer.Draw(probe, model, 720, 400);
            return probe;
        }

        var chart = Draw();
        Check(!renderer.CanZoom && chart.Shapes.Select(s => s.Color).SequenceEqual(
            new[] { heat.LowColor, heat.MiddleColor, heat.HighColor }), "Heatmap signed automatic scale");
        var a = chart.Shapes[0].Bounds;
        var b = chart.Shapes[1].Bounds;
        var c = chart.Shapes[2].Bounds;
        var x = b.X + b.Width / 2;
        var y = b.Y + b.Height / 2;
        Check(renderer.HitTest(a.X + a.Width / 2, c.Y + c.Height / 2) == null &&
            renderer.SelectPointAt(x, y) && renderer.SelectedPoint?.Point.Y == 0 &&
            renderer.SelectedPoint.Point.Column == "09h" && renderer.SelectedPoint.Point.Row == "Monday",
            "Heatmap distinguishes zero from missing cells");
        var draft = new ChartDesign(model);
        var fields = draft.Sections().Single(p => p.Name == "Thang màu").Fields;
        draft.Edit(fields.Single(f => f.Key == "Minimum"), "-5");
        draft.Edit(fields.Single(f => f.Key == "Maximum"), "5");
        draft.Edit(fields.Single(f => f.Key == "LowColor"), "#121212");
        draft.Apply();
        Check(heat.Minimum == -5 && heat.Maximum == 5 && Draw().Shapes[0].Color == 0x121212,
            "Heatmap fixed limits clamp and round trip through designer");
        var restored = ChartXml.Deserialize(ChartXml.Serialize(model));
        Check(restored.Series[0].Items.SequenceEqual(heat.Items), "Heatmap XML preserves nulls and labels");
        heat.Minimum = heat.Maximum = null;
        heat.Items = new[] { ChartPoint.Cell("X", "Y", 5) };
        Check(Draw().Shapes.Single().Color == heat.MiddleColor, "Constant heatmap");
        heat.Items = heat.Items.Concat(heat.Items).ToArray();
        Check(Draw().Labels.Any(s => s.Contains("Duplicate")) && renderer.HitTest(x, y) == null, "Duplicate heatmap coordinate");
        heat.Items = new[] { ChartPoint.Cell("X", "Y", null) };
        Check(Draw().Shapes.Count == 0, "Empty heatmap");
    }
}
