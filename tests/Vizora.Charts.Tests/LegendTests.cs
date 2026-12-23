using System;
using System.Linq;
using Vizora.Charts.Samples;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private sealed class TestLegend : ChartLegend
    {
        internal int Drawn;
        internal bool CorrectFont = true;
        protected override void DrawItem(IChartCanvas canvas, LegendItem item, BarGeometry bounds, ChartTheme theme)
        {
            Drawn++;
            if (canvas is IChartFontCanvas font)
            {
                CorrectFont &= font.FontFamily == FontFamily && font.Italic == Italic;
            }

            base.DrawItem(canvas, item, bounds, theme);
        }
    }

    private sealed class FontProbe : ChartLegend
    {
        internal (string family, double size, bool bold, bool italic) Actual;

        protected override void DrawItem(IChartCanvas canvas, LegendItem item, BarGeometry bounds, ChartTheme theme)
        {
            var styled = (IChartFontCanvas)canvas;
            Actual = (styled.FontFamily, EffectiveFontSize(canvas), EffectiveBold(canvas), styled.Italic);
            base.DrawItem(canvas, item, bounds, theme);
        }
    }

    private sealed class AxisProbe : IChartFontCanvas, IChartTextDefaults
    {
        public string FontFamily
        {
            get;
            set;
        } = "Georgia";
        public bool Italic
        {
            get;
            set;
        } = true;
        public double FontSize => 18;
        public bool Bold => true;
        public readonly System.Collections.Generic.List<string> Labels = new();
        public void Line(double x, double y, double x2, double y2, int color, double width)
        {
        }
        public void Fill(double x, double y, double width, double height, double radius, int color)
        {
        }
        public double Measure(string text, double size, bool bold)
        {
            if (size != FontSize || bold != Bold || FontFamily != "Georgia" || !Italic)
            {
                throw new Exception("Axis font mismatch: " + text);
            }

            return text.Length * size / 2;
        }
        public void Text(string text, double x, double y, double size, int color, bool bold)
        {
            Measure(text, size, bold);
            Labels.Add(text);
        }
    }

    private static void TestFontInheritance()
    {
        var legend = new FontProbe();
        var model = new ChartModel { Legend = legend };
        Gallery.Update(model, 16, 0);
        using var font = new System.Drawing.Font("Arial", 12,
            System.Drawing.FontStyle.Bold | System.Drawing.FontStyle.Italic);
        using var control = new WinForms.ChartControl { Model = model, Width = 800, Height = 420, Font = font };
        using var bitmap = new System.Drawing.Bitmap(800, 420);
        control.DrawToBitmap(bitmap, control.ClientRectangle);
        Check(legend.Actual == ("Arial", 16.0, true, true), "WinForms legend inherits font and converts points to DIP");
        control.Font = System.Drawing.SystemFonts.DefaultFont;
        control.DrawToBitmap(bitmap, control.ClientRectangle);
        Check(legend.Actual.family == control.Font.Name && !legend.Actual.bold, "WinForms refreshes cached font");

        var plot = new Wpf.ChartControl { Model = model };
        var host = new System.Windows.Controls.Border { Child = plot };
        System.Windows.Documents.TextElement.SetFontFamily(host, new System.Windows.Media.FontFamily("Georgia"));
        System.Windows.Documents.TextElement.SetFontSize(host, 18);
        System.Windows.Documents.TextElement.SetFontWeight(host, System.Windows.FontWeights.Bold);
        System.Windows.Documents.TextElement.SetFontStyle(host, System.Windows.FontStyles.Italic);
        host.Measure(new System.Windows.Size(800, 420));
        host.Arrange(new System.Windows.Rect(0, 0, 800, 420));
        host.UpdateLayout();
        Check(legend.Actual == ("Georgia", 18.0, true, true), "WPF inherits parent typography");
        using var dc = new System.Windows.Media.DrawingVisual().RenderOpen();
        var canvas = new Wpf.WpfCanvas(dc, 1, plot);
        var renderer = new ChartRenderer();
        legend.FontSize = 14;
        legend.Bold = false;
        legend.Italic = false;
        renderer.Draw(canvas, model, 800, 420);
        Check(legend.Actual == ("Georgia", 14.0, false, false) && canvas.Italic, "partial legend overrides leave axes unchanged");
        var axes = new AxisProbe();
        var axisModel = new ChartModel();
        Gallery.Update(axisModel, 16, 0);
        axisModel.Title = "";
        axisModel.Legend.Visible = false;
        new ChartRenderer().Draw(axes, axisModel, 800, 420);
        Check(axes.Labels.Any(t => t.StartsWith("T")) && axes.Labels.Any(t => t.EndsWith("%")) &&
              axes.Labels.Any(t => double.TryParse(t, out _)), "X and both Y axes measure and draw with chart font");
        legend.ResetFont();
        new ChartMotion().Render(renderer, canvas, model, 800, 420, true, 650, 380, 0);
        Check(legend.Actual == ("Georgia", 18.0, true, true), "reset legend font during animated rendering");
    }

    private static void TestLegends()
    {
        TestFontInheritance();
        var renderer = new ChartRenderer();
        var model = new ChartModel();
        var legend = new TestLegend { FontFamily = "Georgia", Bold = true, Italic = true, FontSize = 18 };
        model.Legend = legend;
        var notices = 0;
        Gallery.Update(model, 2, 0);
        model.Changed += (_, _) => notices++;
        var data = model.DataRevision;
        legend.Visible = false;
        Check(notices == 1 && data == model.DataRevision && Draw().Swatches.Count == 0, "hide legend without data change");
        legend.Visible = true;
        foreach (var position in new[] { LegendPosition.Top, LegendPosition.Bottom, LegendPosition.Left, LegendPosition.Right })
        {
            legend.Position = position;
            var probe = Draw();
            var marker = probe.Swatches.First();
            var bars = probe.Shapes.Where(s => s.Bounds.Width > 10).Select(s => s.Bounds).ToArray();
            Check(probe.Swatches.Count == 2 && bars.Length == 12 && bars.All(b => position switch
            {
                LegendPosition.Left => b.X > marker.X,
                LegendPosition.Right => b.X + b.Width < marker.X,
                LegendPosition.Top => b.Y > marker.Y,
                _ => b.Y + b.Height < marker.Y
            }), "legend outside plot " + position);
        }
        Check(legend.Drawn == 8, "custom item drawing");
        Gallery.Update(model, 18, 0);
        foreach (LegendPosition position in Enum.GetValues(typeof(LegendPosition)))
        {
            legend.Position = position;
            renderer.ClearSelection();
            var probe = Draw();
            var marker = probe.Swatches[1];
            Check(probe.Swatches.Count == 5 && renderer.SelectSliceAt(marker.X, marker.Y) &&
                  renderer.SelectedSlice?.Index == 1, "interactive doughnut legend " + position);
            legend.Visible = false;
            Check(Draw().Swatches.Count == 0 && renderer.SelectedSlice?.Index == 1, "hidden legend retains selection " + position);
            legend.Visible = true;
        }
        using var bitmap = new System.Drawing.Bitmap(800, 460);
        using var graphics = System.Drawing.Graphics.FromImage(bitmap);
        var gdi = new WinForms.GdiCanvas(graphics);
        var motion = new ChartMotion();
        foreach (var mode in new[] { 2, 8, 16, 18, 19 })
        {
            Gallery.Update(model, mode, 0);
            foreach (LegendPosition position in Enum.GetValues(typeof(LegendPosition)))
            {
                legend.Position = position;
                renderer.Draw(gdi, model, 800, 460);
                motion.Invalidate();
                motion.Render(renderer, gdi, model, 800, 460, true, 650, 380, 0);
                motion.Render(renderer, gdi, model, 800, 460, true, 650, 380, 650);
                if (gdi.FontFamily != "Segoe UI" || gdi.Italic)
                {
                    throw new Exception("Font scope leaked");
                }
            }
        }
        Check(legend.CorrectFont, "legend font applies only inside legend in static and animated scenes");
        model.Legend = new ChartLegend();
        var before = notices;
        legend.Bold = false;
        Check(notices == before, "detached legend no longer invalidates model");

        Probe Draw()
        {
            var p = new Probe();
            renderer.Draw(p, model, 800, 460);
            return p;
        }
    }
}
