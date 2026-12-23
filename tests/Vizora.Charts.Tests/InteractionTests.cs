using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Vizora.Charts.Samples;
using Forms = System.Windows.Forms;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestInteraction()
    {
        var model = new ChartModel();
        Gallery.Update(model, 23, 0);
        var renderer = new ChartRenderer();
        var views = 0;
        renderer.ViewChanged += (_, _) => views++;
        var probe = Draw();
        var marker = probe.Shapes[40].Bounds;
        var x = marker.X + marker.Width / 2;
        var y = marker.Y + marker.Height / 2;
        var text = renderer.HitTest(x, y);
        Check(text != null && renderer.SelectPointAt(x, y) && renderer.SelectedPoint?.Tooltip == text, "Cartesian point selection");
        Check(!renderer.ZoomAt(2, -1, -1) && !renderer.Zoom(double.NaN) && renderer.ZoomAt(2, x, y), "zoom bounds");
        Draw();
        Check(renderer.HitTest(x, y) == text && renderer.ZoomFactor == 2, "zoom pinned to cursor");
        Check(renderer.BeginDrag(x, y), "drag begins inside plot");
        renderer.EndDrag(x + 18, y + 20);
        Draw();
        Check(renderer.HitTest(x + 18, y + 20) == text && renderer.SelectedPoint?.Tooltip == text, "pan preserves selection");
        Check(renderer.Zoom(1000) && renderer.ZoomFactor == 32 && !renderer.Zoom(2), "zoom capped");
        Draw();
        Check(renderer.Pan(100000, 100000) && !renderer.Pan(100000, 100000), "pan clamped");
        Check(renderer.ResetView() && !renderer.ResetView() && views >= 5, "reset view events");
        Draw();
        Check(renderer.HitTest(x, y) == text && renderer.Execute(ChartCommand.Clear), "reset positions and escape selection");
        Check(renderer.Execute(ChartCommand.Next) && renderer.SelectedPoint?.Point.Date.Day == 1 &&
            renderer.Execute(ChartCommand.Previous) && renderer.SelectedPoint?.Point.Date == new DateTime(2026, 2, 17),
            "keyboard navigation wraps");
        renderer.Zoom(2);
        model.Theme = ChartTheme.Dark;
        probe = Draw();
        Check(probe.Shapes[0].Color == ChartTheme.Dark.Background && renderer.ZoomFactor == 2 &&
            renderer.SelectedPoint != null, "theme preserves view and selection");
        model.Theme = ChartTheme.Light;
        Gallery.Update(model, 18, 0);
        Draw();
        Check(renderer.SelectedPoint == null && !renderer.Zoom(2) && renderer.ZoomFactor == 1 &&
            renderer.Execute(ChartCommand.Next) && renderer.SelectedSlice?.Index == 0, "new model data resets viewport and keyboard works on ring");

        foreach (var mode in new[] { 0, 1, 2, 3, 6, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 23, 24 })
        {
            Gallery.Update(model, mode, 0);
            Draw();
            Check(renderer.Execute(ChartCommand.Next) && renderer.SelectedPoint != null &&
                renderer.Zoom(1.25) && Draw().Labels.Count > 0, "selection and zoom " + mode);
        }
        var items = Enumerable.Range(0, 100000).Select(i => new ChartPoint(i,
            i == 50000 ? 100 : i == 50001 ? -100 : i == 60000 ? (double?)null : 0)).ToArray();
        model.Series.Clear();
        model.Series.Add(new LineSeries { Items = items });
        probe = Draw();
        var peak = probe.Shapes.OrderBy(s => s.Bounds.Y).First().Bounds;
        Check(probe.Segments < 4000 && renderer.SelectPointAt(peak.X + 4.5, peak.Y + 4.5) &&
            renderer.SelectedPoint?.Point.X == 50000, "100k reduction retains source extrema");
        Check(probe.Segments == probe.Shapes.Count / 2 - 2, "sampling preserves line breaks");
        TestNativeInput();
        return;

        Probe Draw()
        {
            var canvas = new Probe();
            renderer.Draw(canvas, model, 920, 440);
            return canvas;
        }
    }

    private static void TestNativeInput()
    {
        var model = new ChartModel { Theme = ChartTheme.Dark };
        Gallery.Update(model, 23, 0);
        using var wf = new MouseChart { Model = model, Width = 920, Height = 440 };
        using var image = new System.Drawing.Bitmap(920, 440);
        image.SetResolution(96, 96);
        wf.PaintImage(image);
        var wpf = new Wpf.ChartControl { Model = model };
        var size = new Size(920, 440);
        wpf.Measure(size);
        wpf.Arrange(new Rect(size));
        wpf.UpdateLayout();
        Check(wpf.Execute(ChartCommand.Next) && wpf.SelectedPoint != null && wf.SelectedPoint == null, "independent native point selection");
        wf.Key(Forms.Keys.Right);
        wf.Wheel(400, 180);
        Check(wf.SelectedPoint != null && wf.ZoomFactor > 1 && wpf.ZoomFactor == 1, "WinForms wheel and keyboard");
        wf.Key(Forms.Keys.Home);
        wf.Key(Forms.Keys.Escape);
        Check(wf.ZoomFactor == 1 && wf.SelectedPoint == null, "native reset and clear");
        wpf.ClearSelection();
        wpf.ZoomAt(1.6, 490, 230);
        wpf.UpdateLayout();
        wpf.Execute(ChartCommand.Next);
        wpf.UpdateLayout();
        var selected = new RenderTargetBitmap(920, 440, 96, 96, PixelFormats.Pbgra32);
        selected.Render(wpf);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(selected));
        using var file = File.Create("Interactive-Dark-Wpf.png");
        encoder.Save(file);
        Check(wpf.SelectedPoint != null && wpf.SelectedPoint == wpf.GetValue(Wpf.ChartControl.SelectedPointProperty),
            "WPF read-only selected point binding");
    }

    private static void TestDpi()
    {
        foreach (var culture in new[] { "vi-VN", "en-US" })
        {
            foreach (var scale in new[] { 1, 1.25, 1.5, 1.75, 2 })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                var width = (int)(720 * scale);
                var height = (int)(400 * scale);
                using var image = new System.Drawing.Bitmap(width, height);
                image.SetResolution((float)(96 * scale), (float)(96 * scale));
                using var wf = new MouseChart { Width = width, Height = height };
                var wpf = new Wpf.ChartControl();
                VisualTreeHelper.SetRootDpi(wpf, new DpiScale(scale, scale));
                for (var i = 0; i < Gallery.Modes.Length; i++)
                {
                    var model = new ChartModel { Theme = culture == "vi-VN" ? ChartTheme.Dark : ChartTheme.Light };
                    Gallery.Update(model, i, 0);
                    wf.Model = model;
                    wpf.Model = model;
                    wf.PaintImage(image);
                    var size = new Size(720, 400);
                    wpf.Measure(size);
                    wpf.Arrange(new Rect(size));
                    wpf.UpdateLayout();
                    var target = new RenderTargetBitmap(width, height, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
                    target.Render(wpf);
                    var bytes = new byte[width * height * 4];
                    target.CopyPixels(bytes, width * 4, 0);
                    var wfInk = 0;
                    var wpfInk = 0;
                    for (var y = 6; y < height; y += 5)
                    {
                        for (var x = 6; x < width; x += 5)
                        {
                            if ((image.GetPixel(x, y).ToArgb() & 0xffffff) != model.Theme.Background)
                            {
                                wfInk++;
                            }

                            var j = (y * width + x) * 4;
                            if ((bytes[j] | bytes[j + 1] << 8 | bytes[j + 2] << 16) != model.Theme.Background)
                            {
                                wpfInk++;
                            }
                        }
                    }

                    if (wfInk < 15 || wpfInk < 15 || bytes[3] != 255)
                    {
                        throw new Exception($"Blank frame {culture}, {scale}, {i}");
                    }
                }
                Check(true, $"all {Gallery.Modes.Length} modes, both renderers, {culture}, scale {scale}");
            }
        }
    }
}
