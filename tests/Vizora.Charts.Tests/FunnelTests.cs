using System;
using System.Linq;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestFunnel()
    {
        var model = new ChartModel();
        model.Legend.Visible = false;
        var funnel = new FunnelSeries
        {
            StageGap = 6,
            Colors = new[] { 0x112233, 0x445566 },
            Items = new[]
            {
                new ChartPoint("Lead", 100),
                new ChartPoint("Trial", 60),
                new ChartPoint("Sale", 15)
            }
        };
        model.Series.Add(funnel);
        var renderer = new ChartRenderer();
        Probe Render()
        {
            var probe = new Probe();
            renderer.Draw(probe, model, 800, 420);
            return probe;
        }

        var chart = Render();
        var top = chart.Polygons[0];
        var next = chart.Polygons[1];
        var last = chart.Polygons[2];
        double Width((double X, double Y)[] vertices) => vertices[1].X - vertices[0].X;
        Check(chart.Polygons.Count == 3 && !renderer.CanZoom &&
            Math.Abs(Width(next) / Width(top) - .6) < 1e-9 &&
            Math.Abs(Width(last) / Width(next) - .25) < 1e-9 &&
            next[0].X == top[3].X && Math.Abs(next[0].Y - top[3].Y - 6) < 1e-9,
            "Funnel widths follow stage counts and respect gaps");

        var x = (top[0].X + top[1].X) / 2;
        var y = (last[0].Y + last[2].Y) / 2;
        Check(chart.Labels.Contains("25%") && renderer.HitTest(x, y)?.Contains("25%") == true &&
            renderer.HitTest(top[0].X + 1, top[2].Y - 2) == null &&
            renderer.HitTest(x, top[2].Y + 2) == null, "Funnel conversion and trapezoid hit test");
        Check(renderer.SelectPointAt(x, y) && renderer.SelectedPoint?.Point.Category == "Sale",
            "Funnel stage selection");
        renderer.ClearSelection();

        funnel.ShowPercentages = false;
        funnel.ShowLabels = false;
        funnel.ShowValues = false;
        var hidden = Render();
        Check(!hidden.Labels.Contains("Sale") && !hidden.Labels.Contains(15d.ToString("N1")) && !hidden.Labels.Contains("25%"),
            "Funnel optional labels");
        var xml = ChartXml.Serialize(model);
        var copy = ChartXml.Deserialize(xml);
        Check(copy.Series[0] is FunnelSeries restored && restored.StageGap == 6 && !restored.ShowValues &&
            restored.Colors.SequenceEqual(funnel.Colors) && ChartXml.Serialize(copy) == xml, "Funnel XML round trip");

        funnel.ShowPercentages = true;
        funnel.Items = new[] { new ChartPoint("A", 0), new ChartPoint("B", 8), new ChartPoint("C", 10) };
        var growing = Render();
        Check(growing.Labels.Contains("—") && growing.Labels.Contains("125%") &&
            growing.Polygons[0][0].X == growing.Polygons[0][1].X, "Funnel preserves order and handles zero denominators");
        funnel.Items = new[] { new ChartPoint("A", 0) };
        Check(Render().Polygons.Count == 0, "Funnel rejects all-zero input");
        funnel.Items = new[] { new ChartPoint("A", 1), new ChartPoint("B", -1) };
        Check(Render().Polygons.Count == 0, "Funnel rejects negative values");
        funnel.Items = new[] { new ChartPoint("A", 1), new ChartPoint("A", 2) };
        Check(Render().Polygons.Count == 0, "Funnel rejects duplicate stages");
        funnel.Items = new[] { new ChartPoint("A", 1) };
        Check(Render().Polygons.Count == 1, "Funnel supports one stage");
        model.Series.Add(new ColumnSeries());
        Check(Render().Polygons.Count == 0, "Funnel is standalone");
    }
}
