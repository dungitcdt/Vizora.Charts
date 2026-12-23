using System;
using System.Linq;
using Vizora.Charts.Samples;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestRangeBand()
    {
        var model = new ChartModel
        {
            LabelFormatter = p => $"X{p.X}",
            ValueFormatter = v => $"{v}u"
        };
        var band = new RangeBandSeries
        {
            Name = "Limits",
            FillOpacity = 90,
            Items = new[] {
                new ChartPoint(4, 8), new ChartPoint(4, 10),
                new ChartPoint(0, -6), new ChartPoint(0, -10), new ChartPoint(0, -8),
                new ChartPoint(1, -2), new ChartPoint(1, 2)
            }
        };
        model.Series.Add(band);
        var renderer = new ChartRenderer();
        var result = Draw();
        var p = result.Polygons.Single();
        Check(typeof(RangeBandSeries).Assembly != typeof(SeriesBase).Assembly &&
              typeof(RoundedColumnSeries).Assembly == typeof(RangeBandSeries).Assembly,
              "both custom series are outside Core");
        Check(p.Length == 6 && result.Opacity == 90 && p[0].X == p[5].X && p[0].Y < p[5].Y &&
            p[1].X > p[0].X && Math.Abs((p[2].X - p[1].X) / (p[1].X - p[0].X) - 3) < .001,
            "sorted X and proportional spacing, paired polygon vertices");
        Check(renderer.HitTest(p[0].X, p[0].Y) == "X0  ·  Limits   -10u – -6u" &&
            renderer.HitTest(p[2].X, p[3].Y) == "X4  ·  Limits   8u – 10u",
            "inclusive edges, formatted extrema and negative values");
        var x = p[0].X + .75 * (p[1].X - p[0].X);
        var top = p[0].Y + .75 * (p[1].Y - p[0].Y);
        var bottom = p[5].Y + .75 * (p[4].Y - p[5].Y);
        Check(renderer.HitTest(x, top - 1) == null && renderer.HitTest(x, bottom + 1) == null &&
            renderer.HitTest(x, (top + bottom) / 2) == "X1  ·  Limits   -2u – 2u",
            "interpolated edges, not bounding box, with nearest sample");
        model.Series.Add(new LineSeries { Name = "Actual", Items = new[] { new ChartPoint(1, 0) } });
        Draw();
        Check(renderer.HitTest(p[1].X, (p[1].Y + p[4].Y) / 2)?.Contains("Actual") == true,
            "overlaid markers win hit testing");
        model.Series.RemoveAt(1);
        Draw(370);
        Check(renderer.HitTest(p[2].X, p[2].Y) == null, "resize drops old regions");

        band.Items = new[] {
            new ChartPoint(0, 0), new ChartPoint(1, 0),
            new ChartPoint(2, double.NaN),
            new ChartPoint(3, -1), new ChartPoint(3, 1),
            new ChartPoint(4, null),
            new ChartPoint(5, 0), new ChartPoint(6, 0)
        };
        var runs = Draw().Polygons;
        var x0 = runs[0][0].X;
        var dx = runs[0][1].X - x0;
        var y = runs[0][0].Y;
        Check(runs.Count == 2 && renderer.HitTest(x0 + dx / 2, y) != null &&
            renderer.HitTest(x0 + dx * 2, y) == null && renderer.HitTest(x0 + dx * 4, y) == null &&
            renderer.HitTest(x0 + dx * 3, y)?.Contains("-1u – 1u") == true,
            "missing samples, collapsed runs and an isolated range");
        band.Items = new[] { new ChartPoint(0, null) };
        Check(Draw().Polygons.Count == 0 && renderer.HitTest(x0, y) == null, "all missing clears tooltip");

        var demo = new ChartModel();
        Gallery.Update(demo, 7, 0);
        var dateProbe = new Probe();
        renderer.Draw(dateProbe, demo, 620, 440);
        Check(dateProbe.Labels.Contains("T06"), "June tick retained on narrow charts");
        var may = dateProbe.Polygons.First()[4];
        var july = dateProbe.Polygons.Last()[0];
        Check(renderer.HitTest(may.X, may.Y)?.Contains("T05") == true &&
            renderer.HitTest((may.X + july.X) / 2, (may.Y + july.Y) / 2) == null,
            "date labels and missing June");
        Gallery.Update(demo, 6, 0);
        var original = demo.Series.First().Items.ToArray();
        var changes = 0;
        demo.Changed += (_, _) => changes++;
        Gallery.Update(demo, 6, 1);
        Check(changes == 1 && !original.SequenceEqual(demo.Series.First().Items),
            "new forecast data in one update");
        return;

        Probe Draw(int width = 900)
        {
            var probe = new Probe();
            renderer.Draw(probe, model, width, 450);
            return probe;
        }
    }
}
