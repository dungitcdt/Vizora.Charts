using System;
using System.Linq;
using Vizora.Charts.Samples;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestRadar()
    {
        var renderer = new ChartRenderer();
        var model = new ChartModel { RadarMaximum = 100 };
        var a = new RadarSeries
        {
            Name = "A",
            Items = new[]
            {
                new ChartPoint("N", 100), new ChartPoint("E", 100),
                new ChartPoint("S", 100), new ChartPoint("W", 100)
            }
        };
        var b = new RadarSeries
        {
            Name = "B",
            Items = new[]
            {
                new ChartPoint("S", 80), new ChartPoint("W", 65),
                new ChartPoint("E", 50), new ChartPoint("N", 30)
            }
        };
        model.Series.Add(a);
        model.Series.Add(b);
        var frame = Draw();
        var outer = frame.Polygons[0];
        var inner = frame.Polygons[1];

        var cx = outer[0].X;
        var cy = outer[1].Y;
        Check(outer[0].Y < cy && outer[1].X > cx && outer[2].Y > cy && outer[3].X < cx &&
              Math.Abs((inner[1].X - cx) / (outer[1].X - cx) - .5) < .0001, "radar aligns categories clockwise");
        var p = inner[1];
        Check(renderer.HitTest(p.X, p.Y)?.Contains("B") == true && renderer.SelectPointAt(p.X, p.Y) &&
            renderer.SelectedPoint?.Point.Category == "E" && renderer.Execute(ChartCommand.Next) &&
            renderer.SelectedPoint?.Point.Category == "S", "radar point hit and keyboard navigation");
        Check(!renderer.CanZoom && !renderer.Zoom(2) && !renderer.Pan(10, 10), "radar keeps a fixed center");

        var motion = new ChartMotion();
        motion.Render(renderer, new Probe(), model, 800, 450, true, 600, 400, 0);
        var mid = new Probe();
        motion.Render(renderer, mid, model, 800, 450, true, 600, 400, 300);
        Check(Math.Abs(mid.Polygons[0][0].Y - (cy + outer[0].Y) / 2) < .001, "radar expands from center");

        b.Items = b.Items.Take(3).ToArray();
        Check(Draw().Polygons.Count == 1 && renderer.SelectedPoint == null, "radar gaps suppress incomplete fills");
        a.FillOpacity = 0;
        a.ShowMarkers = false;
        Check(Draw().Polygons.Count == 0 && renderer.HitTest(outer[0].X, outer[0].Y) != null, "radar outline only");
        model.Series.Add(new LineSeries());
        Check(Draw().Labels.Any(l => l.Contains("Radar")) && renderer.HitTest(p.X, p.Y) == null, "reject mixed radar");
        model.Series.Clear();
        model.Series.Add(a);
        a.Items = new[] { new ChartPoint("X", 1), new ChartPoint("Y", 2) };
        Check(Draw().Labels.Single().Contains("3"), "radar needs three axes");
        a.Items = new[] { new ChartPoint("X", 1), new ChartPoint("Y", 2), new ChartPoint("Z", -1) };
        Check(Draw().Labels.Single().Contains("negative"), "radar rejects negative scores");
        a.Items = new[] { new ChartPoint("X", 1), new ChartPoint("Y", 2), new ChartPoint("Z", 101) };
        Check(Draw().Labels.Single().Contains("limit"), "radar validates fixed maximum");
        model.RadarMaximum = null;
        a.FillOpacity = 40;
        Check(Draw().Polygons.Count == 1, "radar automatically scales");
        Gallery.Update(model, Gallery.RadarMode, 0);
        model.Legend.Position = LegendPosition.Left;
        Check(Draw().Polygons.All(poly => poly.Length == 6), "radar demo and side legend");

        Probe Draw()
        {
            var canvas = new Probe();
            renderer.Draw(canvas, model, 800, 450);
            return canvas;
        }
    }
}
