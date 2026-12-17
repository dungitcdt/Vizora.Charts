using System;
using System.Linq;
using Vizora.Charts.Samples;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestCandlesAndRings()
    {
        var renderer = new ChartRenderer();
        var model = new ChartModel();
        var candles = new CandlestickSeries
        {
            Items = new[]
            {
                new ChartPoint("A", 10, 20, 8, 15),
                new ChartPoint("B", 15, 23, 7, 12),
                new ChartPoint("C", 12, 12, 12, 12)
            }
        };
        model.Series.Add(candles);
        model.Legend.Visible = false;
        var canvas = new Probe();
        renderer.Draw(canvas, model, 800, 440);
        var bodies = canvas.Shapes.Where(s => s.Color == candles.RisingColor ||
            s.Color == candles.FallingColor).ToArray();
        Check(bodies.Length == 3 && bodies[0].Color == candles.RisingColor &&
            bodies[1].Color == candles.FallingColor && bodies[2].Bounds.Height >= 1, "OHLC and doji");
        var rejected = false;

        try
        {
            _ = new ChartPoint("A", 10, 11, 8, 15);
        }
        catch (ArgumentException)
        {
            rejected = true;
        }

        Check(rejected, "Reject OHLC outside the wick");
        Gallery.Update(model, Gallery.GaugeMode, 0);
        var gauge = (GaugeSeries)model.Series[0];
        gauge.CornerRadius = 0;
        canvas = new Probe();
        renderer.Draw(canvas, model, 800, 440);
        var rings = canvas.Sectors.Skip(1).Select(s => s.Geometry).ToArray();
        Check(rings.Select(r => Math.Round(r.SweepAngle)).SequenceEqual(new[] { 81d, 135d, 189d }) &&
            rings[0].OuterRadius < rings[1].InnerRadius && rings[1].OuterRadius < rings[2].InnerRadius,
            "Gauge uses independent concentric scales");
        Gallery.Update(model, 20, 0);
        model.Legend.Visible = false;
        Gallery.SetPieLabels(model, true, true);
        var connected = new Probe();
        renderer.Draw(connected, model, 840, 420);
        using var bitmap = new System.Drawing.Bitmap(840, 420);

        using (var graphics = System.Drawing.Graphics.FromImage(bitmap))
        {
            graphics.Clear(System.Drawing.Color.White);
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            renderer.Draw(new WinForms.GdiCanvas(graphics), model, 840, 420);
        }

        bitmap.Save("Circular-Outside-WinForms.png", System.Drawing.Imaging.ImageFormat.Png);
        Gallery.SetPieLabels(model, true, false);
        var detached = new Probe();
        renderer.Draw(detached, model, 840, 420);
        Check(connected.Lines == detached.Lines + 14 && connected.Labels.SequenceEqual(detached.Labels) &&
            detached.Labels.Count(label => label.Contains("%")) == 7, "Outside labels with optional leaders");
    }
}
