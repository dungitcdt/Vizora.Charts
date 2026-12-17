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
                CorrectFont &= font.FontFamily == FontFamily && font.Italic == Italic;
            base.DrawItem(canvas, item, bounds, theme);
        }
    }

    private static void TestLegends()
    {
        var renderer = new ChartRenderer();
        var model = new ChartModel();
        var legend = new TestLegend { FontFamily = "Georgia", Bold = true, Italic = true, FontSize = 18 };
        model.Legend = legend;
        var notices = 0;
        Gallery.Update(model, 2, 0);
        model.Changed += (_, _) => notices++;
        long data = model.DataRevision;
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
        foreach (int mode in new[] { 2, 8, 16, 18, 19 })
        {
            Gallery.Update(model, mode, 0);
            foreach (LegendPosition position in Enum.GetValues(typeof(LegendPosition)))
            {
                legend.Position = position;
                renderer.Draw(gdi, model, 800, 460);
                motion.Invalidate();
                motion.Render(renderer, gdi, model, 800, 460, true, 650, 380, 0);
                motion.Render(renderer, gdi, model, 800, 460, true, 650, 380, 650);
                if (gdi.FontFamily != "Segoe UI" || gdi.Italic) throw new Exception("Font scope leaked");
            }
        }
        Check(legend.CorrectFont, "legend font applies only inside legend in static and animated scenes");
        model.Legend = new ChartLegend();
        int before = notices;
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
