using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    [DllImport("user32.dll")]
    private static extern int GetGuiResources(IntPtr process, int flags);

    private static void Benchmark()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        using var process = Process.GetCurrentProcess();
        using var forms = new WinForms.ChartControl();
        using var graphics = forms.CreateGraphics();
        var scale = graphics.DpiX / 96.0;
        forms.Size = new System.Drawing.Size((int)(920 * scale), (int)(440 * scale));
        using var bitmap = new System.Drawing.Bitmap(forms.Width, forms.Height);
        bitmap.SetResolution(graphics.DpiX, graphics.DpiY);
        var wpf = new Wpf.ChartControl();
        var size = new Size(920, 440);
        var timer = new Stopwatch();
        Console.WriteLine("points,core_ms,winforms_ms,wpf_ms,hover_us,managed_delta_mb,gdi_delta");
        foreach (var count in new[] { 200, 1000, 10000, 100000 })
        {
            var model = new ChartModel { Title = "Line" };
            model.Series.Add(new LineSeries
            {
                ShowMarkers = false,
                Items = Enumerable.Range(0, count).Select(i => new ChartPoint(i, Math.Sin(i * .005) * 50 + i * .0003)).ToArray()
            });
            forms.Model = model;
            wpf.Model = model;
            var renderer = new ChartRenderer();
            var gdi = GetGuiResources(process.Handle, 0);
            var start = GC.GetTotalMemory(true);
            timer.Restart();
            renderer.Draw(new Probe(), model, 920, 440);
            var layout = timer.Elapsed.TotalMilliseconds;
            timer.Restart();
            forms.DrawToBitmap(bitmap, forms.ClientRectangle);
            var wfTime = timer.Elapsed.TotalMilliseconds;
            timer.Restart();
            wpf.Measure(size);
            wpf.Arrange(new Rect(size));
            wpf.UpdateLayout();
            var output = new RenderTargetBitmap(920, 440, 96, 96, PixelFormats.Pbgra32);
            output.Render(wpf);
            var wpfTime = timer.Elapsed.TotalMilliseconds;
            timer.Restart();
            for (var i = 0; i < 1000; i++)
            {
                renderer.HitTest(60 + i % 820, 90 + i % 285);
            }

            var hover = timer.Elapsed.TotalMilliseconds;
            var memory = (GC.GetTotalMemory(true) - start) / 1048576.0;
            var handles = GetGuiResources(process.Handle, 0) - gdi;
            if (count > 200)
            {
                Console.WriteLine($"{count},{layout:F2},{wfTime:F2},{wpfTime:F2},{hover:F3},{memory:F2},{handles}");
            }

            GC.KeepAlive(renderer);
        }
    }
}
