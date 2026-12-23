using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Drawing.Drawing2D;
using Drawing = System.Drawing;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private sealed class MarkerProbe : ChartLegend
    {
        public void Draw(IChartCanvas canvas)
        {
            DrawMarker(canvas, new LegendItem("Legend", 0, 0), new BarGeometry(47.31, 9.36, 10, 10));
        }
    }

    private sealed class LeaderLineProbe : Probe, IPixelCanvas, IChartCanvas
    {
        public PixelSnapper Pixels
        {
            get;
        } = new(1.5, 1.5, .25, .75);

        public int Leaders;
        public int Separators;
        public bool Unchanged = true;

        void IChartCanvas.Line(double x1, double y1, double x2, double y2, int color, double width)
        {
            if (width != 1)
            {
                if (!Pixels.SmoothLines)
                {
                    Separators++;
                }
                return;
            }

            var original = (x1, y1, x2, y2, width);
            Pixels.Line(ref x1, ref y1, ref x2, ref y2, ref width);
            Unchanged &= original == (x1, y1, x2, y2, width);
            Leaders++;
        }
    }

    private static void TestPieLeaderLines()
    {
        foreach (var mode in new[] { PixelSnappingMode.Auto, PixelSnappingMode.Always })
        {
            foreach (var series in new CircularSeries[] { new PieSeries(), new DoughnutSeries() })
            {
                var model = new ChartModel { PixelSnapping = mode };
                model.Legend.Visible = false;
                series.ShowLabels = true;
                series.LabelPosition = PieLabelPosition.Outside;
                series.Items = new[] { new ChartPoint("A", 1), new ChartPoint("B", 3) };
                model.Series.Add(series);

                foreach (var animated in new[] { false, true })
                {
                    var probe = new LeaderLineProbe();
                    var renderer = new ChartRenderer();
                    var motion = new ChartMotion();
                    motion.Render(renderer, probe, model, 641, 421, animated, 500, 500, 0);
                    Check(probe.Leaders == 4 && probe.Unchanged && probe.Separators == 2 &&
                        !probe.Pixels.SmoothLines && probe.Pixels.Mode == mode,
                        $"{series.GetType().Name} unsnapped leaders, {mode}, animated={animated}");
                }

                series.ShowLeaderLines = false;
                var hidden = new LeaderLineProbe();
                new ChartRenderer().Draw(hidden, model, 641, 421);
                Check(hidden.Leaders == 0 && hidden.Separators == 2, "Hidden leaders preserve separators");
            }
        }
    }

    private static void TestPixelSnapping()
    {
        TestPieLeaderLines();
        var model = new ChartModel();
        Check(model.PixelSnapping == PixelSnappingMode.Auto, "Default pixel mode");
        var design = new ChartDesign(model);
        design.Preview.PixelSnapping = PixelSnappingMode.Always;
        design.Apply();
        Check(model.PixelSnapping == PixelSnappingMode.Always &&
            ChartXml.Deserialize(ChartXml.Serialize(model)).PixelSnapping == PixelSnappingMode.Always,
            "Pixel mode survives designer and XML");

        using var forms = new WinForms.ChartControl { PixelSnapping = PixelSnappingMode.None, Model = model };
        var wpf = new Wpf.ChartControl { Model = model };
        Check(wpf.PixelSnapping == PixelSnappingMode.None, "Shared model receives pending mode");
        model.Series.Add(new ColumnSeries { Items = new[] { new ChartPoint("A", 15), new ChartPoint("B", 10) } });
        var svg = ChartExport.Svg(model);
        var pdf = ChartExport.Pdf(model);
        wpf.PixelSnapping = PixelSnappingMode.Always;
        Check(forms.PixelSnapping == PixelSnappingMode.Always &&
            ChartExport.Svg(model) == svg && ChartExport.Pdf(model).SequenceEqual(pdf),
            "Pixel snapping affects both controls and preserves vector output");

        foreach (var scale in new[] { 1d, 1.25, 1.5, 1.75, 2 })
        {
            var width = (int)(120 * scale);
            var height = (int)(80 * scale);
            int At(double dip) => (int)(dip * scale);
            void Paint(IChartCanvas canvas)
            {
                canvas.Fill(9.31, 5.17, 24.37, 26.21, 0, 0);
                new MarkerProbe().Draw(canvas);
                canvas.Line(70.28, 6.31, 70.28, 33.5, 0, 1);
                canvas.Line(8.27, 47.34, 66.2, 47.34, 0, 2);
                canvas.Fill(80.33, 5.2, 18.37, 24.25, 4, 0);
                canvas.Fill(104.34, 5.31, .03, 26.21, 0, 0);
                canvas.Fill(8.31, 60.1, 26.4, 10, 0, 0);
                canvas.Fill(34.71, 60.1, 18.6, 10, 0, 0);
            }

            void Verify(string name, Func<int, int, int> red)
            {
                var id = $"{name} {scale:P0}";
                void Row(string label, int a, int b, int expected)
                {
                    var values = Enumerable.Range(At(a), At(b) - At(a)).Select(x => red(x, At(14))).ToArray();
                    Check(values.All(r => r == 0 || r == 255) && values.Count(r => r == 0) == expected,
                        $"{id} {label} edges");
                }
                int Span(double a, double b) => (int)(b * scale + .5) - (int)(a * scale + .5);
                Row("column", 6, 38, Span(9.31, 33.68));
                Row("legend", 43, 61, Span(47.31, 57.31));
                Row("axis", 65, 75, (int)(scale + .5));
                Row("rounded bar", 76, 101, Span(80.33, 98.70));
                Row("tiny", 102, 111, 1);
                var line = Enumerable.Range(At(42), At(10)).Select(y => red(At(30), y)).ToArray();
                Check(line.All(r => r == 0 || r == 255) && line.Count(r => r == 0) == (int)(scale * 2 + .5),
                    id + " horizontal stroke");
                Check(Enumerable.Range(At(12), At(38)).All(x => red(x, At(65)) == 0), id + " shared edge");
            }

            using var bitmap = new Drawing.Bitmap(width, height);
            using (var graphics = Drawing.Graphics.FromImage(bitmap))
            {
                graphics.Clear(Drawing.Color.White);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.ScaleTransform((float)scale, (float)scale);
                Paint(new WinForms.GdiCanvas(graphics));
            }
            Verify("WinForms", (x, y) => bitmap.GetPixel(x, y).R);
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, 120, 80));
                Paint(new Wpf.WpfCanvas(dc, scale));
            }
            var target = new RenderTargetBitmap(width, height, scale * 96, scale * 96, PixelFormats.Pbgra32);
            target.Render(visual);
            var bytes = new byte[width * height * 4];
            target.CopyPixels(bytes, width * 4, 0);
            Verify("WPF", (x, y) => bytes[(y * width + x) * 4 + 2]);
        }

        var grid = new PixelSnapper(1.5, 1.5, .25, .75);
        var x = 3.19;
        var y = 5.34;
        var w = 10.7;
        var h = 15.3;
        var r = 0d;
        grid.Mode = PixelSnappingMode.None;
        grid.Rectangle(ref x, ref y, ref w, ref h, ref r);
        Check(x == 3.19 && y == 5.34 && w == 10.7 && h == 15.3, "None preserves coordinates");
        grid.Mode = PixelSnappingMode.Auto;
        grid.Moving = MovingEdges.Top;
        grid.Rectangle(ref x, ref y, ref w, ref h, ref r);
        Check(Math.Abs(x * 1.5 + .25 - 5) < 1e-8 && Math.Abs(y - 5.34) < 1e-8 &&
            Math.Abs((y + h) * 1.5 + .75 - 32) < 1e-8, "Auto keeps moving top and snaps fixed baseline");
        grid.Mode = PixelSnappingMode.Always;
        grid.Rectangle(ref x, ref y, ref w, ref h, ref r);
        Check(Math.Abs(y * 1.5 + .75 - 9) < 1e-8, "Always snaps moving edges");
    }
}
