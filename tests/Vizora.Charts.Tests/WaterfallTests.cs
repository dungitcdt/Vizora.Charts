using System;
using System.Linq;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestWaterfall()
    {
        var model = new ChartModel();
        model.Legend.Visible = false;
        var series = new WaterfallSeries
        {
            Color = 0x334488,
            IncreaseColor = 0x008877,
            DecreaseColor = 0xcc4455,
            WidthRatio = .72,
            Items = new[]
            {
                ChartPoint.WaterfallStart("Open", 10),
                new ChartPoint("Cost", -15),
                ChartPoint.WaterfallSubtotal("Partial"),
                new ChartPoint("Sale", 8),
                new ChartPoint("Flat", 0),
                ChartPoint.WaterfallTotal("Close")
            }
        };
        model.Series.Add(series);
        var renderer = new ChartRenderer();
        Probe Render()
        {
            var canvas = new Probe();
            renderer.Draw(canvas, model, 840, 400);
            return canvas;
        }

        var chart = Render();
        var bars = chart.Shapes.Select(s => s.Bounds).ToArray();
        var zero = bars[0].Y + bars[0].Height;
        var unit = bars[0].Height / 10;
        Check(bars.Length == 6 && Math.Abs(bars[1].Y - bars[0].Y) < 1e-6 &&
            Math.Abs(bars[1].Height - 15 * unit) < 1e-6 && Math.Abs(bars[2].Y - zero) < 1e-6 &&
            Math.Abs(bars[2].Height - 5 * unit) < 1e-6 && Math.Abs(bars[5].Height - 3 * unit) < 1e-6,
            "Waterfall crosses zero and preserves the running balance through totals");
        Check(chart.Shapes[1].Color == series.DecreaseColor && chart.Shapes[3].Color == series.IncreaseColor &&
            chart.Shapes[5].Color == series.Color && chart.Labels.Contains("+" + 8d.ToString("N1")) && bars[4].Height == 1,
            "Waterfall colors, signed change and zero step");
        string? Hover(int index)
        {
            var bar = bars[index];
            return renderer.HitTest(bar.X + bar.Width / 2, bar.Y + bar.Height / 2);
        }
        Check(Hover(3)?.Contains($"{-5:N1} → {3:N1}") == true && Hover(5)?.EndsWith(3d.ToString("N1")) == true,
            "Waterfall hover reports the actual balance");

        series.ShowConnectors = false;
        series.ShowValues = false;
        var plain = Render();
        Check(plain.Lines == chart.Lines - 5 && !plain.Labels.Contains("+" + 8d.ToString("N1")), "Waterfall optional lines and labels");
        var xml = ChartXml.Serialize(model);
        var copy = ChartXml.Deserialize(xml);
        Check(copy.Series[0] is WaterfallSeries restored && !restored.ShowConnectors &&
            restored.Items[2].WaterfallKind == WaterfallPointKind.Subtotal && ChartXml.Serialize(copy) == xml,
            "Waterfall XML preserves roles and style");

        series.Items = new[] { new ChartPoint("A", 8), new ChartPoint("B", 8), new ChartPoint("C", 8) };
        var updated = Render().Shapes;
        Check(updated.Count == 3 && updated[2].Bounds.Y >= 0 &&
            Math.Abs(updated[2].Bounds.Y + updated[2].Bounds.Height - updated[1].Bounds.Y) < 1e-6,
            "Waterfall recalculates cumulative axis limits without a total marker");
        series.Items = new[] { new ChartPoint("A", 1), ChartPoint.WaterfallStart("B", 10) };
        Check(Render().Shapes.Count == 0, "Waterfall rejects misplaced opening balance");
        series.Items = new[] { new ChartPoint("A", 1), new ChartPoint("A", 2) };
        Check(Render().Shapes.Count == 0, "Waterfall rejects duplicate categories");
        series.Items = new[] { new ChartPoint("A", double.MaxValue), new ChartPoint("B", double.MaxValue) };
        Check(Render().Shapes.Count == 0, "Waterfall rejects cumulative overflow");
    }
}
