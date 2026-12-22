using System;
using System.Linq;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestRanges()
    {
        var chart = new ChartModel();
        chart.Legend.Visible = false;
        var renderer = new ChartRenderer();
        var column = new InspectColumns
        {
            Items = new[]
            {
                ChartPoint.Range("Cold", -18, -7),
                ChartPoint.Range("Mixed", -4, 12),
                new ChartPoint("Missing", null),
                ChartPoint.Range("Equal", 7, 7),
                new ChartPoint("Standard", 15)
            }
        };
        chart.Series.Add(column);
        Probe Draw()
        {
            var canvas = new Probe();
            renderer.Draw(canvas, chart, 800, 420);
            return canvas;
        }

        var result = Draw();
        var bars = column.Segments;
        Check(bars.Length == 4 && bars[0].Start == -18 && bars[0].End == -7 &&
            bars[1].Start == -4 && bars[1].End == 12 && bars[3].Start == 0 && column.RequiresZero,
            "Ranges can be negative, cross zero and coexist with ordinary values and gaps");
        var equal = result.Shapes[2].Bounds;
        Check(equal.Height == 1 && renderer.HitTest(equal.X + equal.Width / 2, equal.Y + 2)?.Contains("Δ 0") == true,
            "Equal endpoints leave a visible and selectable tick");
        column.Stacking = StackMode.Stacked;
        Check(Draw().Shapes.Count == 0, "Ranges cannot be stacked");
        chart.Series.Clear();
        foreach (var horizontal in new[] { false, true })
        {
            ColumnSeries series = horizontal ? new BarSeries() : new ColumnSeries();
            series.Items = new[] { ChartPoint.Range(1, 110, 125), ChartPoint.Range(2, 120, 145) };
            series.RangeLabels = RangeLabelMode.Span;
            chart.Series.Add(series);
            var rendered = Draw();
            var first = rendered.Shapes[0].Bounds;
            var second = rendered.Shapes[1].Bounds;
            var ratio = horizontal ? first.Width / second.Width : first.Height / second.Height;
            Check(Math.Abs(ratio - .6) < 1e-8 && !series.RequiresZero && !rendered.Labels.Contains(0d.ToString("N1")) &&
                rendered.Labels.Contains(15d.ToString("N1")), "Range length and domain " + horizontal);
            var x = first.X + first.Width / 2;
            var y = first.Y + first.Height / 2;
            Check(renderer.HitTest(x, y)?.Contains($"{110:N1} → {125:N1}") == true &&
                renderer.SelectPointAt(x, y) && renderer.SelectedPoint?.Point.Low == 110,
                "Range hover and selection " + horizontal);
            renderer.ClearSelection();
            var motion = new ChartMotion();
            var moving = new Probe();
            motion.Render(renderer, new Probe(), chart, 800, 420, true, 600, 400, 0);
            motion.Render(renderer, moving, chart, 800, 420, true, 600, 400, 300);
            var half = moving.Shapes[0].Bounds;
            Check(horizontal ? half.Width < first.Width && Near(half.X, first.X)
                : half.Height < first.Height && Near(half.Y + half.Height, first.Y + first.Height),
                "Entrance starts at the lower endpoint " + horizontal);
            var xml = ChartXml.Serialize(chart);
            var restored = ChartXml.Deserialize(xml);
            Check(restored.Series[0].Items.SequenceEqual(series.Items), "Numeric range XML " + horizontal);
            chart.Series.Clear();
        }

        var group = new ColumnSeries { Items = new[] { ChartPoint.Range("A", 3, 8) } };
        chart.Series.Add(group);
        chart.Series.Add(new ColumnSeries { Items = new[] { ChartPoint.Range("A", 6, 9) } });
        var grouped = Draw().Shapes;
        Check(grouped[0].Bounds.X + grouped[0].Bounds.Width <= grouped[1].Bounds.X, "Grouped ranges");
        var original = ChartXml.Serialize(chart);
        try
        {
            ChartXml.Apply(chart, original.Replace("Low=\"3\"", "Low=\"99\""));
            throw new Exception("Reversed range was accepted");
        }
        catch (FormatException)
        {
            Check(ChartXml.Serialize(chart) == original, "Invalid XML leaves ranges unchanged");
        }

        foreach (var low in new[] { double.NaN, double.NegativeInfinity, 12 })
        {
            try
            {
                ChartPoint.Range("A", low, 10);
                throw new Exception("Invalid range accepted");
            }
            catch (ArgumentException)
            {
                Check(true, "Reject invalid range " + low);
            }
        }

        static bool Near(double a, double b) => Math.Abs(a - b) < 1e-6;
    }
}
