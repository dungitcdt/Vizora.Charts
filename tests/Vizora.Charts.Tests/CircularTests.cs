using System;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Vizora.Charts.Samples;
using Forms = System.Windows.Forms;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private sealed class MouseChart : WinForms.ChartControl
    {
        public void PaintImage(System.Drawing.Bitmap bitmap)
        {
            using var g = System.Drawing.Graphics.FromImage(bitmap);
            g.Clear(System.Drawing.Color.White);
            using var args = new Forms.PaintEventArgs(g, ClientRectangle);
            OnPaint(args);
        }
        public void LeftClick(int x, int y) => OnMouseDown(new Forms.MouseEventArgs(Forms.MouseButtons.Left, 1, x, y, 0));
        public void Release(int x, int y) => OnMouseUp(new Forms.MouseEventArgs(Forms.MouseButtons.Left, 1, x, y, 0));
        public void Wheel(int x, int y) => OnMouseWheel(new Forms.MouseEventArgs(Forms.MouseButtons.None, 0, x, y, 120));
        public void Key(Forms.Keys key) => OnKeyDown(new Forms.KeyEventArgs(key));
    }

    private sealed class SeparatorProbe : Probe, IChartCanvas
    {
        public readonly System.Collections.Generic.List<(int Color, double Width)> Strokes = new();

        void IChartCanvas.Line(double x1, double y1, double x2, double y2, int color, double width)
        {
            Strokes.Add((color, width));
        }
    }

    private static void TestSeparators(CircularSeries series)
    {
        var chart = new ChartModel { Theme = ChartTheme.Dark };
        chart.Legend.Visible = false;
        chart.Series.Add(series);
        series.Items = new[] { new ChartPoint("A", 1), new ChartPoint("B", 2), new ChartPoint("C", 3) };

        SeparatorProbe Render()
        {
            var canvas = new SeparatorProbe();
            new ChartRenderer().Draw(canvas, chart, 600, 400);
            return canvas;
        }

        var defaults = Render();
        Check(series.SeparatorWidth == 2 && series.SeparatorColor == null && defaults.Strokes.Count == 3 &&
            defaults.Strokes.All(s => s == (chart.Theme.Background, 2d)), "Separators follow the chart background");
        series.SeparatorColor = 0x159652;
        series.SeparatorWidth = .5;
        series.SweepAngle = 180;
        var half = Render();
        Check(half.Strokes.Count == 2 && half.Strokes.All(s => s == (0x159652, .5)), "Partial arc separators");
        var copy = (CircularSeries)ChartXml.Deserialize(ChartXml.Serialize(chart)).Series[0];
        Check(copy.SeparatorWidth == .5 && copy.SeparatorColor == 0x159652, "Separator XML round trip");
        series.ExplodeDistance = 12;
        Check(Render().Strokes.Count == 0, "No separators between exploded slices");
        series.ExplodeDistance = 0;
        series.SeparatorWidth = 0;
        Check(Render().Strokes.Count == 0, "Zero width disables separators");
    }

    private static void TestCircular()
    {
        TestSeparators(new PieSeries());
        TestSeparators(new DoughnutSeries());
        var renderer = new ChartRenderer();
        var model = new ChartModel();
        var pie = new PieSeries
        {
            Name = "Chi phí",
            Colors = new[] { 0x127557, 0x21459a },
            StartAngle = 315,
            Items = new[] {
                new ChartPoint("A", 1), new ChartPoint("B", null), new ChartPoint("C", 0),
                new ChartPoint("D", 2), new ChartPoint("E", 1)
            }
        };
        model.Series.Add(pie);
        var probe = Draw();
        var first = probe.Sectors[0].Geometry;
        Check(probe.Sectors.Count == 3 && probe.Sectors.Sum(s => s.Geometry.SweepAngle) == 360 &&
            first.SweepAngle == 90 && probe.Sectors[1].Color == 0x21459a, "slice shares and source color indexes");
        Check(Hit(0, 75)?.Label == "A" && Hit(45 - .001, 75)?.Label == "A" &&
              Hit(45, 75)?.Index == 3 && Hit(225, 75)?.Label == "E" && Hit(315, 75)?.Index == 0,
            "clockwise half-open boundaries across 360 degrees");
        Check(Hit(90, first.OuterRadius)?.Percentage == 50 && Hit(90, first.OuterRadius + 1) == null,
            "outer edge and exterior");
        Check(Enumerable.Range(0, 3600).All(i =>
        {
            var p = first.At(i / 10.0, 80);
            return probe.Sectors.Count(s => s.Geometry.Contains(p.X, p.Y)) == 1;
        }), "every angle belongs to exactly one sector");
        var changes = 0;
        renderer.SelectionChanged += (_, _) => changes++;
        var row = probe.Swatches[1];
        Check(renderer.SelectSliceAt(row.X, row.Y) && renderer.SelectedSlice?.Index == 3 && changes == 1,
            "legend selects original point after missing values");
        var resized = Draw(780);
        var second = resized.Sectors[1].Geometry;
        var outer = second.At(90, second.OuterRadius - 2);
        Check(renderer.SelectedSlice?.Index == 3 && second.OuterRadius > resized.Sectors[0].Geometry.OuterRadius &&
            renderer.HitTest(outer.X, outer.Y)?.Contains("50%") == true, "selection survives resize with matching expanded hit area");
        Check(renderer.SelectSliceAt(outer.X, outer.Y) && renderer.SelectedSlice == null && changes == 2,
            "clicking selected slice again deselects");
        model.ValueFormatter = value => $"{value} đ";
        model.LabelFormatter = p => "Label " + p.Category;
        pie.PercentageFormatter = n => $"{n:0} pct";
        probe = Draw();
        Check(renderer.HitTest(first.X + 70, first.Y) == "Label A  ·  1 đ  (25 pct)", "custom slice formats");
        pie.Items = new[] { new ChartPoint("A", -1), new ChartPoint("B", 10) };
        probe = Draw();
        Check(probe.Sectors.Count == 0 && probe.Labels.Any(s => s.Contains("Chi phí") && s.Contains("Negative")) &&
            renderer.HitTest(first.X + 70, first.Y) == null, "negative values report series name and clear regions");
        pie.Items = new[] { new ChartPoint("A", 0), new ChartPoint("B", double.NaN) };
        Check(Draw().Labels.Contains("No data"), "zero and missing pie values");
        model.Series.Add(new LineSeries());
        Check(Draw().Labels.Any(s => s.Contains("Cartesian")), "mixed circular and Cartesian validation");
        model.Series.Clear();
        pie.Axis = ValueAxis.Secondary;
        model.Series.Add(pie);
        Check(Draw().Sectors.Count == 0, "circular series rejects secondary axis");
        var invalid = false;
        try
        {
            _ = new DoughnutSeries { HoleRatio = 1 };
        }
        catch (ArgumentOutOfRangeException)
        {
            invalid = true;
        }
        Check(invalid, "invalid hole radius rejected");

        Gallery.Update(model, 21, 0);
        var ring = Draw().Sectors.Single().Geometry;
        Check(ring.SweepAngle == 360 && renderer.SliceAt(ring.X, ring.Y) == null &&
              renderer.SliceAt(ring.X + ring.InnerRadius - 1, ring.Y) == null &&
              renderer.SliceAt(ring.X + ring.InnerRadius, ring.Y)?.Index == 1 &&
              !renderer.SelectSliceAt(ring.X, ring.Y), "single ring, inner edge, ignored hole");
        Gallery.Update(model, 20, 0);
        probe = Draw(390, 640);
        var tiny = probe.Swatches.Last();
        Check(probe.Sectors.Count == 7 && probe.Swatches.Count == 7 &&
            renderer.SelectSliceAt(tiny.X, tiny.Y) && renderer.SelectedSlice?.Label == "Khác" &&
            Math.Abs(renderer.SelectedSlice.Percentage - .1) < 1e-8, "portrait legend picks tiny slice");
        Gallery.Update(model, 22, 0);
        Check(Draw().Sectors.Count == 0 && renderer.SelectedSlice == null && renderer.SliceAt(tiny.X, tiny.Y) == null,
            "empty chart drops old selection and geometry");
        Gallery.Update(model, 22, 1);
        Check(Draw().Sectors.Count == 2, "zero chart recovers after update");
        for (var mode = Gallery.FirstCircularMode; mode < Gallery.FirstInteractiveMode; mode++)
        {
            Gallery.Update(model, mode, 0);
            var before = model.Series[0].Items;
            Gallery.Update(model, mode, 1);
            Check(!before.SequenceEqual(model.Series[0].Items) && Draw(620, 310).Sectors.Count > 0,
                "circular demo refresh " + mode);
        }

        return;

        Probe Draw(int width = 920, int height = 440)
        {
            var p = new Probe();
            renderer.Draw(p, model, width, height);
            return p;
        }

        SliceInfo? Hit(double angle, double r)
        {
            var point = first.At(angle, r);
            return renderer.SliceAt(point.X, point.Y);
        }
    }

    private static void VerifyCircularHosts(int mode, MouseChart forms, Wpf.ChartControl wpf, Probe probe,
        System.Drawing.Bitmap bitmap, double scale, byte[] pixels, int width)
    {
        if (mode == 22)
        {
            Check(probe.Sectors.Count == 0 && !forms.SelectSliceAt(260, 190) && !wpf.SelectSliceAt(260, 190),
                "both hosts clear hits for zero total");
            return;
        }
        Check(probe.Sectors.Where(s => s.Geometry.SweepAngle > 4).All(s =>
        {
            var g = s.Geometry;
            var p = g.At(g.StartAngle + g.SweepAngle / 2, g.OuterRadius - 7);
            return ColorMatches(p.X, p.Y, s.Color);
        }), "sector colors match native GDI and WPF " + mode);
        var first = probe.Sectors[0].Geometry;
        if (first.InnerRadius > 0)
        {
            Check(ColorMatches(first.X - first.InnerRadius * .8, first.Y, 0xffffff) &&
                !forms.SelectSliceAt(first.X, first.Y) && !wpf.SelectSliceAt(first.X, first.Y),
                "both hosts leave the doughnut hole empty " + mode);
        }

        if (mode != Gallery.FirstCircularMode)
        {
            return;
        }

        var wfEvents = 0;
        var wpfEvents = 0;
        forms.SelectionChanged += (_, _) => wfEvents++;
        wpf.SelectionChanged += (_, _) => wpfEvents++;
        var p = first.At(first.StartAngle + first.SweepAngle / 2, first.OuterRadius - 22);
        forms.LeftClick((int)(p.X * scale), (int)(p.Y * scale));
        Check(forms.SelectedSlice?.Index == 0 && wpf.SelectedSlice == null && wfEvents == 1,
            "WinForms mouse conversion and independent shared model selection");
        var row = probe.Swatches[1];
        Check(wpf.SelectSliceAt(row.X, row.Y) && wpf.SelectedSlice?.Index == 1 && wpfEvents == 1 &&
            wpf.GetValue(Wpf.ChartControl.SelectedSliceProperty) == wpf.SelectedSlice &&
            forms.SelectedSlice?.Index == 0, "WPF row selection remains local");
        wpf.UpdateLayout();
        var selected = new RenderTargetBitmap(width, 440, 96, 96, PixelFormats.Pbgra32);
        selected.Render(wpf);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(selected));
        using (var output = File.Create("Circular-Selected-Wpf.png"))
        {
            encoder.Save(output);
        }

        forms.ClearSelection();
        wpf.ClearSelection();
        Check(forms.SelectedSlice == null && wpf.SelectedSlice == null && wfEvents == 2 && wpfEvents == 2,
            "clear selection on both hosts");
        return;

        bool ColorMatches(double x, double y, int expected)
        {
            var c = bitmap.GetPixel((int)(x * scale), (int)(y * scale));
            var offset = ((int)y * width + (int)x) * 4;
            var rgb = pixels[offset + 2] << 16 | pixels[offset + 1] << 8 | pixels[offset];
            return (c.ToArgb() & 0xffffff) == expected && rgb == expected;
        }
    }
}
