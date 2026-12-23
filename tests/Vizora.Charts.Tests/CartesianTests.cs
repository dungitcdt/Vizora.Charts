using System;
using System.Linq;
using Vizora.Charts.Samples;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private sealed class InspectColumns : ColumnSeries
    {
        public BarSegment[] Segments = Array.Empty<BarSegment>();
        public override void Draw(SeriesContext context)
        {
            Segments = context.Bars.ToArray();
            base.Draw(context);
        }
    }

    private static void TestCartesian()
    {
        var renderer = new ChartRenderer();
        var model = new ChartModel();

        var a = Add("A1", 3);
        var b = Add("A2", -2);
        var c = Add("A3", 9);
        var d = Add("A4", -8);
        var probe = Draw();
        Check(a.Segments[0].Start == 0 && b.Segments[0].Start == 0 &&
              c.Segments[0].Start == 3 && c.Segments[0].End == 12 &&
              d.Segments[0].Start == -2 && d.Segments[0].End == -10,
              "stack sums separated by sign");
        Check(probe.Shapes.Count == 4 && a.Segments.Length == 2 &&
              probe.Shapes.Select(s => Hit(s.Bounds)).Select((t, i) => t?.Contains("A" + (i + 1)) == true).All(x => x),
              "missing and zero values do not intercept stacked hits");
        foreach (var column in model.Series.Cast<ColumnSeries>())
        {
            column.Stacking = StackMode.Percent;
        }

        probe = Draw();
        Check(a.Segments[0].End == 25 && b.Segments[0].End == -20 &&
              c.Segments[0].End == 100 && d.Segments[0].End == -100 &&
              a.Segments[1].End == 0 && probe.Labels.Contains("-100%") && probe.Labels.Contains("100%"),
              "independent 100% normalization and zero totals");
        Check(Hit(probe.Shapes[3].Bounds)?.Contains($"{-8:N1} (-80%)") == true, "raw value and negative percentage");
        c.StackGroup = "other";
        probe = Draw();
        Check(c.Segments[0].Start == 0 && a.Segments[0].End == 100 &&
              probe.Shapes[0].Bounds.X < probe.Shapes[2].Bounds.X, "independent stack groups");
        c.Stacking = StackMode.None;
        Check(Draw().Labels.Any(t => t.Contains("separate axes")), "reject incompatible units on a shared axis");
        c.Axis = ValueAxis.Secondary;
        Check(Draw().Shapes.Count == 4, "separate value and percentage axes");
        model.Series.Clear();
        var longName = new string('X', 100);
        model.Series.Add(new BarSeries { Name = "North", Items = new[] { new ChartPoint(longName, -4) } });
        model.Series.Add(new BarSeries { Name = "South", Items = new[] { new ChartPoint(longName, 8) } });
        probe = Draw(440);
        var left = probe.Shapes[0].Bounds;
        var right = probe.Shapes[1].Bounds;
        Check(Near(left.X + left.Width, right.X) && left.Y + left.Height < right.Y &&
            Near(left.Width * 2, right.Width), "grouped horizontal bars around zero");
        Check(probe.Labels.Any(t => t.EndsWith("…")) && Hit(left)?.Contains(longName) == true,
            "long axis label shortened, tooltip preserved");
        model.Series.Add(new LineSeries());
        Check(Draw().Labels.Any(t => t.Contains("Horizontal bars")) && Hit(left) == null, "incompatible orientation clears hit data");

        foreach (var mode in new[] { 9, 10, 11, 12 })
        {
            Gallery.Update(model, mode, 0);
            probe = Draw();
            var first = probe.Shapes[0].Bounds;
            var second = probe.Shapes[probe.Shapes.Count / 3].Bounds;
            Check((mode <= 10 ? Near(first.Y, second.Y + second.Height) : Near(first.X + first.Width, second.X))
                && Hit(second)?.Contains("Trực tuyến") == true, "touching stacked segments and hit " + mode);
        }
        Gallery.Update(model, 17, 0);
        probe = Draw();
        Check(probe.Shapes.Count == 16 && Near(probe.Shapes[0].Bounds.X, probe.Shapes[4].Bounds.X)
            && probe.Shapes[8].Bounds.X > probe.Shapes[0].Bounds.X, "grouped stacks in gallery");

        Gallery.Update(model, 13, 0);
        probe = Draw();
        var firstRun = probe.Polygons[0];
        var secondRun = probe.Polygons[1];
        var zero = firstRun.Last().Y;
        Check(probe.Polygons.Count == 2 && Near(zero, secondRun.Last().Y) && secondRun[0].Y > zero &&
            renderer.HitTest((firstRun[firstRun.Length - 3].X + secondRun[0].X) / 2, zero) == null,
            "area gap and negative values");
        Check(renderer.HitTest(secondRun[0].X, (secondRun[0].Y + zero) / 2)?.Contains("T07") == true &&
            renderer.HitTest(secondRun[0].X, zero - 10) == null, "area interior and exterior");

        model = new ChartModel();
        model.Series.Add(new ScatterSeries
        {
            Items = new[] { new ChartPoint(-2, 3), new ChartPoint(-2, -4), new ChartPoint(5, null) }
        });
        probe = Draw();
        var dot = probe.Shapes[0].Bounds;
        Check(probe.Shapes.Count == 2 && probe.Segments == 0 && Near(dot.X, probe.Shapes[1].Bounds.X)
            && Hit(dot) != null && renderer.HitTest(dot.X, dot.Y) == null, "scatter repeated X and circular hit regions");

        model.Series.Clear();
        model.Series.Add(new BubbleSeries { Name = "A", Items = new[] { new ChartPoint(1, 2, 100), new ChartPoint(0, 2000, 0) } });
        model.Series.Add(new BubbleSeries { Name = "B", Items = new[] { new ChartPoint(1, 2, 25) }, SizeFormatter = n => $"{n} orders" });
        probe = Draw();
        Check(probe.Shapes.Count == 2 && Near(probe.Shapes[0].Bounds.Radius, 2 * probe.Shapes[1].Bounds.Radius)
            && Hit(probe.Shapes[1].Bounds)?.Contains("25 orders") == true && !probe.Labels.Contains("2000"),
            "bubble area scales across series, topmost hit, zero size excluded");
        var rejected = false;
        try
        {
            _ = new ChartPoint(0, 0, -1);
        }
        catch (ArgumentOutOfRangeException)
        {
            rejected = true;
        }
        Check(rejected, "negative bubble size rejected");

        Gallery.Update(model, 16, 0);
        probe = Draw();
        var columnBounds = probe.Shapes[0].Bounds;
        var marker = probe.Shapes[12].Bounds;
        Check(probe.Labels.Contains(250d.ToString("N1")) && probe.Labels.Contains("30%") &&
            Hit(marker)?.Contains("14%") == true && Hit(columnBounds)?.Contains("82") == true,
            "two axes format ticks and tooltips independently");
        model.Series[1].Items = new[] { new ChartPoint("T01", 60000) };
        Check(Near(Draw().Shapes[0].Bounds.Height, columnBounds.Height), "secondary magnitude leaves primary scale intact");
        Gallery.Update(model, 0, 0);
        Check(model.SecondaryValueFormatter == null && !Draw().Labels.Any(s => s.Contains("%")), "switch resets axis format");

        for (var mode = 8; mode < Gallery.FirstCircularMode; mode++)
        {
            Gallery.Update(model, mode, 0);
            var previous = model.Series.SelectMany(s => s.Items).ToArray();
            Gallery.Update(model, mode, 1);
            Check(!previous.SequenceEqual(model.Series.SelectMany(s => s.Items)) && Draw(620).Shapes.Count > 0,
                "updated data at narrow width " + mode);
        }

        return;

        Probe Draw(int width = 900)
        {
            var probe = new Probe();
            renderer.Draw(probe, model, width, 450);
            return probe;
        }

        string? Hit(BarGeometry g) => renderer.HitTest(g.X + g.Width / 2, g.Y + g.Height / 2);

        bool Near(double a, double b) => Math.Abs(a - b) < .001;

        InspectColumns Add(string name, double y)
        {
            var c = new InspectColumns
            {
                Stacking = StackMode.Stacked,
                Name = name,
                Items = new[] { new ChartPoint("A", y), new ChartPoint("B", 0), new ChartPoint("C", null) }
            };
            model.Series.Add(c);
            return c;
        }
    }
}
