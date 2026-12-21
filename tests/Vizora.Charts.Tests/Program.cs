using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Vizora.Charts.Samples;
using Forms = System.Windows.Forms;

namespace Vizora.Charts.Tests;

internal sealed class Probe : IPolygonCanvas, IHoverCanvas
{
    double IHoverCanvas.Opacity { set => LastAlpha = value; }
    public double LastAlpha;
    public int ClipDepth;
    public void PushClip(double x, double y, double w, double h) => ClipDepth++;
    public void PopClip() => ClipDepth--;
    public readonly List<(SliceGeometry Geometry, int Color)> Sectors = new();
    public readonly List<(double X, double Y)> Swatches = new();
    public void FillSector(SliceGeometry sector, int color) => Sectors.Add((sector, color));
    public readonly List<(double X, double Y)[]> Polygons = new();
    public readonly List<string> Labels = new();
    public readonly List<(BarGeometry Bounds, int Color)> Shapes = new();
    public byte Opacity;
    public void FillPolygon(IReadOnlyList<(double X, double Y)> vertices, int color, byte opacity)
    {
        Polygons.Add(vertices.ToArray());
        Opacity = opacity;
    }
    public int Segments, Bars, Lines;
    public BarGeometry Last;
    public double Measure(string text, double size, bool bold) => size * text.Length / 2;
    public void Text(string text, double x, double y, double size, int color, bool bold) => Labels.Add(text);
    public void Line(double x1, double y1, double x2, double y2, int color, double width)
    {
        Lines++;
        if (width > 1) Segments++;
    }
    public void Fill(double x, double y, double width, double height, double radius, int color)
    {
        if (width != 10 || height != 10 || radius != 3)
            Shapes.Add((new BarGeometry(x, y, width, height, radius), color));
        else Swatches.Add((x + 5, y + 5));
        if (width > 10) { Bars++; Last = new BarGeometry(x, y, width, height, radius); }
    }
}

internal static partial class Program
{
    private static IEnumerable<Forms.Control> Descendants(Forms.Control parent)
    {
        foreach (Forms.Control child in parent.Controls)
        {
            yield return child;
            foreach (var nested in Descendants(child)) yield return nested;
        }
    }

    private static void Check(bool pass, string name)
    {
        if (!pass) throw new Exception(name);
        Console.WriteLine("PASS " + name);
    }

    private static void TestYAxisMaximum()
    {
        var model = new ChartModel
        {
            NumericScaleUnit = BravoNumericScaleUnitEnum.Million,
            SecondaryNumericScaleUnit = BravoNumericScaleUnitEnum.None,
            ValueFormatter = v => $"L{v}",
            SecondaryValueFormatter = v => $"R{v}"
        };
        var left = new ColumnSeries { Items = new[] { new ChartPoint("A", 50_000_000) } };
        var right = new ColumnSeries
        {
            Axis = ValueAxis.Secondary,
            Items = new[] { new ChartPoint("A", 80) }
        };
        model.Series.Add(left);
        model.Series.Add(right);
        var renderer = new ChartRenderer();
        var sides = new List<YAxisSide>();
        model.YAxisMaximumProvider = (side, automatic) =>
        {
            sides.Add(side);
            if (side == YAxisSide.Left)
            {
                Check(automatic >= 50_000_000, "Left automatic maximum in raw units");
                return 137_000_000;
            }

            Check(automatic >= 80 && automatic < 137, "Right independent automatic maximum");
            return 137;
        };

        var probe = new Probe();
        renderer.Draw(probe, model, 900, 450);
        Check(sides.SequenceEqual(new[] { YAxisSide.Left, YAxisSide.Right })
            && probe.Labels.Contains("L137") && probe.Labels.Contains("R137"), "Two exact Y maximum ticks");
        Check(new ChartDesign(model).Preview.YAxisMaximumProvider == model.YAxisMaximumProvider,
            "Y maximum callback retained in preview");

        model.Series.Remove(left);
        sides.Clear();
        renderer.Draw(new Probe(), model, 900, 450);
        Check(sides.SequenceEqual(new[] { YAxisSide.Right }), "Only visible Y axis invokes callback");

        ValueScale Scale()
        {
            return ValueScale.Create(model, new BarLayout(model.RenderSeries), ValueAxis.Secondary, 6)!;
        }

        model.YAxisMaximumProvider = null;
        var original = Scale().Ticks;
        foreach (var limit in new double?[] { null, 0, -10, double.NaN, double.PositiveInfinity })
        {
            model.YAxisMaximumProvider = (_, _) => limit;
            Check(Scale().Ticks.SequenceEqual(original), "Automatic fallback for missing or invalid max");
        }

        model.YAxisMaximumProvider = (_, _) => 63;
        var limited = Scale();
        Check(limited.ClipsMaximum && limited.Ticks.Last() == 63 && limited.Ratio(63) == 1
            && limited.Ratio(80) > 1 && right.Items[0].Y == 80, "Lower max clips without altering data");
        right.Stacking = StackMode.Percent;
        model.YAxisMaximumProvider = (_, automatic) => automatic + 15;
        var percent = Scale();
        Check(percent.TickText(percent.Ticks.Last()) == "115%", "Percentage axis maximum");
    }

    private static void TestXAxisLabelLength()
    {
        const string name = "Nông thủy sản Đồng Tháp";
        var model = new ChartModel();
        model.Series.Add(new ColumnSeries { Items = new[] { new ChartPoint(name, 10) } });
        var renderer = new ChartRenderer();

        Probe DrawLabels()
        {
            var canvas = new Probe();
            renderer.Draw(canvas, model, 900, 450);
            return canvas;
        }

        Check(DrawLabels().Labels.Contains(name), "Default X label");
        model.XAxisLabelMaxLength = 9;
        var probe = DrawLabels();
        Check(probe.Labels.Contains("Nông thủy..."), "X label length excludes suffix");
        var bar = probe.Last;
        Check(renderer.HitTest(bar.X + bar.Width / 2, bar.Y + 1)?.Contains(name) == true,
            "X label tooltip retains full name");
        model.LabelFormatter = _ => "Nông thủy";
        Check(DrawLabels().Labels.Contains("Nông thủy"), "Exact length after formatting");
        model.XAxisLabelMaxLength = 1;
        model.LabelFormatter = _ => "a\u0301b";
        Check(DrawLabels().Labels.Contains("a\u0301..."), "Combining accent stays with letter");
        var design = new ChartDesign(model);
        design.Preview.XAxisLabelMaxLength = 9;
        design.Apply();
        Check(ChartXml.Deserialize(ChartXml.Serialize(model)).XAxisLabelMaxLength == 9,
            "X label length Designer and XML");
    }

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            if (args.Contains("--benchmark")) { Benchmark(); return 0; }
            if (args.Contains("--api")) { PublicApi(args); return 0; }
            if (args.Contains("--dpi")) { TestDpi(); return 0; }
            if (args.Contains("--hover-preview")) { HoverPreview(); return 0; }
            if (args.Contains("--motion-preview")) { MotionPreview(); return 0; }
            if (args.Contains("--motion-hosts")) { TestMotionHosts(); return 0; }
            if (args.Contains("--designer-hosts"))
            {
                TestDesignerHosts();
                return 0;
            }

            TestChartXml();
            TestPalettes();
            TestNumericScale();
            TestXAxisLabelLength();
            TestYAxisMaximum();
            TestBinding();
            TestPivot();
            TestRadar();
            TestSankey();
            TestHeatMap();
            TestTreeMap();
            TestWaterfall();
            TestFunnel();
            TestLineOptions();
            TestSeriesStyles();
            TestRanges();
            TestCandlesAndRings();
            TestLegends();
            TestMotion();
            TestHover();
            TestInteraction();
            TestRangeBand();
            TestCartesian();
            TestCircular();
            var chart = new ChartModel();
            var renderer = new ChartRenderer();
            var changes = 0;
            chart.Changed += (_, _) => changes++;
            Gallery.Update(chart, 4, 0);
            var probe = new Probe();
            renderer.Draw(probe, chart, 900, 450);
            Check(probe.Segments == 9 && changes == 1, "gap and batched update");
            var old = chart.Series[0];
            Gallery.Update(chart, 3, 0);
            old.Name = "Removed";
            Check(changes == 2, "unsubscribe removed series");
            probe = new Probe();
            renderer.Draw(probe, chart, 900, 450);
            var bar = probe.Last;
            Check(probe.Bars == 12 && !bar.Contains(bar.X, bar.Y) &&
                renderer.HitTest(bar.X + bar.Width / 2, bar.Y + 1)?.Contains("T12") == true, "rounded geometry and tooltip");
            chart.Series.Clear();
            renderer.Draw(probe, chart, 900, 450);
            Check(renderer.HitTest(bar.X + bar.Width / 2, bar.Y + 1) == null, "clear hit data");
            chart.Series.Add(new LineSeries { Items = new[] { new ChartPoint("A", 7), new ChartPoint("B", double.NaN) } });
            renderer.Draw(probe, chart, 900, 450);
            Check(probe.Segments == 0, "constant and NaN");

            using var forms = new MouseChart { Model = chart };
            var wpf = new Wpf.ChartControl { Model = chart };
            for (var mode = 0; mode < Gallery.Modes.Length; mode++)
            {
                Gallery.Update(chart, mode, 0);
                probe = new Probe();
                renderer.Draw(probe, chart, 900, 450);
                if (mode < 3) Check(probe.Bars == new[] { 0, 24, 12 }[mode] &&
                    probe.Segments == new[] { 22, 0, 11 }[mode], "geometry " + mode);
                var width = mode % 2 == 0 ? 920 : 620;
                var circular = mode >= Gallery.FirstCircularMode && mode < Gallery.FirstInteractiveMode;
                if (circular)
                {
                    probe = new Probe();
                    renderer.Draw(probe, chart, width, 440);
                }
                using var graphics = forms.CreateGraphics();
                var scale = graphics.DpiX / 96.0;
                forms.Size = new System.Drawing.Size((int)Math.Round(width * scale), (int)Math.Round(440 * scale));
                using var bitmap = new System.Drawing.Bitmap(forms.Width, forms.Height);
                bitmap.SetResolution(graphics.DpiX, graphics.DpiY);
                forms.DrawToBitmap(bitmap, forms.ClientRectangle);
                var size = new Size(width, 440);
                wpf.Measure(size);
                wpf.Arrange(new Rect(size));
                wpf.UpdateLayout();
                var output = new RenderTargetBitmap(width, 440, 96, 96, PixelFormats.Pbgra32);
                output.Render(wpf);
                var pixels = new byte[width * 440 * 4];
                output.CopyPixels(pixels, width * 4, 0);
                Check(pixels.Count(b => b < 200) > 1000 && pixels[3] == 255 &&
                    Enumerable.Range(0, forms.Width).Any(x => bitmap.GetPixel(x, (int)(25 * scale)).R < 200), "WinForms + WPF " + mode);
                if (mode == 6 || mode == 7)
                {
                    Check(probe.Polygons.Count == (mode == 6 ? 1 : 2), "continuous runs " + mode);
                    // Look for a translucent blue area, excluding the opaque blue outline and legend.
                    bool IsBand(int r, int g, int b) => r > 180 && b - r > 22 && g > r;
                    int wfCount = 0, wpfCount = 0;
                    for (var y = 90; y < 398; y += 3)
                    for (var x = 60; x < width - 22; x += 3)
                    {
                        var c = bitmap.GetPixel((int)(x * scale), (int)(y * scale));
                        var offset = (y * width + x) * 4;
                        if (IsBand(c.R, c.G, c.B)) wfCount++;
                        if (IsBand(pixels[offset+2], pixels[offset+1], pixels[offset])) wpfCount++;
                    }
                    Check(wfCount > 300 && wpfCount > 300 &&
                        Math.Abs(wfCount - wpfCount) < wpfCount * .1, "comparable translucent fills " + mode);
                }
                if (mode >= 8 && mode < Gallery.FirstCircularMode)
                {
                    int gdi = 0, media = 0;
                    for (var y = 86; y < 398; y += 2)
                    for (var x = 60; x < width - 22; x += 2)
                    {
                        var c = bitmap.GetPixel((int)(x * scale), (int)(y * scale));
                        var offset = (y * width + x) * 4;
                        if (c.B - c.R > 30 || c.G - c.R > 30) gdi++;
                        if (pixels[offset] - pixels[offset+2] > 30 || pixels[offset+1] - pixels[offset+2] > 30) media++;
                    }
                    Check(gdi > 100 && media > 100 && Math.Abs(gdi - media) < media * .2, "Cartesian fills on both hosts " + mode);
                }
                if (mode == 2 || mode >= 6)
                {
                    var prefix = mode == 2 ? "" : mode >= Gallery.FirstInteractiveMode ? $"Interactive-{mode}-" : circular ? $"Circular-{mode}-"
                        : mode >= 8 ? $"Cartesian-{mode}-" : $"RangeBand-{mode}-";
                    bitmap.Save(prefix + "WinForms.png", System.Drawing.Imaging.ImageFormat.Png);
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(output));
                    using var stream = File.Create(prefix + "Wpf.png");
                    encoder.Save(stream);
                }
                if (circular)
                    VerifyCircularHosts(mode, forms, wpf, probe, bitmap, scale, pixels, width);
                if (chart.Series.FirstOrDefault() is TreeMapSeries)
                {
                    Check(forms.Execute(ChartCommand.Next) && forms.Execute(ChartCommand.DrillDown) &&
                        wpf.Execute(ChartCommand.Next) && wpf.Execute(ChartCommand.DrillDown) &&
                        forms.TreeMapPath == "Điện tử" && wpf.TreeMapPath == forms.TreeMapPath,
                        $"Both controls drill into Treemap {mode}");
                    forms.DrawToBitmap(bitmap, forms.ClientRectangle);
                    wpf.InvalidateVisual();
                    wpf.UpdateLayout();
                    var drilled = new RenderTargetBitmap(width, 440, 96, 96, PixelFormats.Pbgra32);
                    drilled.Render(wpf);
                    var snapshot = new PngBitmapEncoder();
                    snapshot.Frames.Add(BitmapFrame.Create(drilled));
                    using var file = File.Create($"Interactive-{mode}-Drill-Wpf.png");
                    snapshot.Save(file);
                    Check(forms.DrillUp() && wpf.DrillUp(), $"Both controls drill up {mode}");
                }
            }
            Gallery.Update(chart, 2, 0);
            var original = chart.Series[0].Items[0].Y;
            var before = changes;
            Gallery.Update(chart, 2, 1);
            Check(changes == before + 1 && chart.Series[0].Items[0].Y != original, "update existing model");
            using var demo = new Samples.WinForms.DemoForm();
            var window = new Samples.Wpf.MainWindow();
            Check(Descendants(demo).OfType<WinForms.ChartControl>().Single().Model?.Series.First() is ColumnSeries &&
                window.Chart.Series.Last() is LineSeries, "both demos open with column and line");
            var selector = Descendants(demo).OfType<Forms.ComboBox>().Single(c => c.Name == "Mode");
            var wpfSelector = (System.Windows.Controls.ComboBox)window.FindName("Mode");
            foreach (var index in Enumerable.Range(0, Gallery.Modes.Length))
            {
                selector.SelectedIndex = index;
                wpfSelector.SelectedIndex = index;
                var formsModel = Descendants(demo).OfType<WinForms.ChartControl>().Single().Model!;
                if (index == Gallery.StackedAreaMode)
                {
                    var inspector = Descendants(demo).OfType<SeriesInspector>().Single();
                    var host = (System.Windows.Forms.Integration.WindowsFormsHost)window.FindName("InspectorHost");
                    TestInspector(inspector, formsModel);
                    TestInspector((SeriesInspector)host.Child, window.Chart);
                }
                Check(formsModel.Title == window.Chart.Title &&
                    formsModel.Series.Select(s => s.GetType()).SequenceEqual(window.Chart.Series.Select(s => s.GetType())) &&
                    formsModel.Series.SelectMany(s => s.Items).SequenceEqual(window.Chart.Series.SelectMany(s => s.Items)) &&
                    (formsModel.Series.First() is RangeBandSeries) == (index == 6 || index == 7),
                    "demo selectors switch consistently " + index);
            }
            window.Close();
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
