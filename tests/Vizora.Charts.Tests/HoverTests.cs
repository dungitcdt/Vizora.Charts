using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Vizora.Charts.Samples;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestHover()
    {
        var model = new ChartModel();
        var renderer = new ChartRenderer();
        for (var mode = 0; mode < Gallery.Modes.Length; mode++)
        {
            Gallery.Update(model, mode, 0);
            var source = new Probe();
            renderer.Draw(source, model, 820, 420);
            if (mode == 22)
            {
                Check(renderer.HoverAt(230, 140, 0, 160) == null && !renderer.Animating, "empty chart has no animation");
                continue;
            }
            var x = 0d;
            var y = 0d;
            if (mode == Gallery.GaugeMode)
            {
                var track = source.Sectors[0].Geometry;
                (x, y) = track.At(75, track.InnerRadius + (track.OuterRadius - track.InnerRadius) / 6);
            }
            else if (source.Sectors.Count > 0)
            {
                var g = source.Sectors[0].Geometry;
                (x, y) = g.At(g.StartAngle + g.SweepAngle / 2, (g.OuterRadius + g.InnerRadius) / 2);
                Check(renderer.HoverAt(g.X, g.Y, 0, 0) == null || g.InnerRadius == 0, "ignore hole " + mode);
                renderer.ResetHover();
            }
            else if (mode is Gallery.StackedAreaMode or Gallery.PercentAreaMode)
            {
                (x, y) = source.Polygons.Last()[0];
            }
            else if (mode is Gallery.FunnelMode or Gallery.NeckMode or Gallery.PyramidMode)
            {
                var stage = source.Polygons[0];
                x = (stage[0].X + stage[1].X) / 2;
                y = (stage[0].Y + stage[3].Y) / 2;
            }
            else if (mode is Gallery.ExplodedPieMode or Gallery.HalfRingMode)
            {
                var slice = source.Polygons[0];
                x = slice.Average(p => p.X);
                y = slice.Average(p => p.Y);
            }
            else if (mode == Gallery.OhlcMode)
            {
                for (var row = 80; row < 380 && x == 0; row += 2)
                {
                    for (var col = 70; col < 780; col += 3)
                    {
                        if (renderer.HitTest(col, row) != null)
                        {
                            x = col;
                            y = row;
                            break;
                        }
                    }
                }
            }
            else if (mode == 6 || mode == 7)
            {
                var poly = source.Polygons[0];
                x = poly[0].X;
                y = (poly[0].Y + poly.Last().Y) / 2;
            }
            else if (mode is Gallery.ExploreMode or Gallery.GuidesMode or Gallery.DrillMode or Gallery.LabelsMode)
            {
                var column = source.Shapes.First(s => s.Bounds.Width > 12 && s.Bounds.Width <= 70 && s.Bounds.Height > 20);
                x = column.Bounds.X + column.Bounds.Width / 2;
                y = column.Bounds.Y + column.Bounds.Height / 2;
            }
            else if (mode == Gallery.BulletMode)
            {
                var bar = source.Shapes.First(s => s.Bounds.Width > 30 && s.Bounds.Height < 60);
                x = bar.Bounds.X + bar.Bounds.Width / 2;
                y = bar.Bounds.Y + bar.Bounds.Height / 2;
            }
            else if (mode == 24)
            {
                for (var row = 84; row < 380; row++)
                {
                    if (renderer.HitTest(235, row) != null)
                    {
                        x = 235;
                        y = row;
                        break;
                    }
                }
            }
            else
            {
                var b = source.Shapes[0].Bounds;
                x = b.X + b.Width / 2;
                y = b.Y + b.Height / 2;
            }
            var text = renderer.HitTest(x, y);
            var hover = renderer.HoverAt(x, y, 0, 160);
            var first = Overlay(20);
            renderer.HoverAt(x, y, 40, 160);
            var last = Overlay(160);
            var grown = last.Sectors.Count > 0
                ? last.Sectors.Last().Geometry.OuterRadius > first.Sectors.Last().Geometry.OuterRadius
                : last.Shapes.Count > 0 && last.Shapes[0].Bounds.Width > first.Shapes[0].Bounds.Width;
            if (model.Series.FirstOrDefault() is CircularSeries circular && circular is not GaugeSeries)
            {
                if (last.Polygons.Count > 0)
                {
                    grown = last.Polygons.Last()[0] != first.Polygons.Last()[0];
                }
                else
                {
                    var a1 = first.Sectors.Last().Geometry;
                    var a2 = last.Sectors.Last().Geometry;
                    grown = a1.OuterRadius == a2.OuterRadius && (a1.X != a2.X || a1.Y != a2.Y);
                }
            }
            if (mode is Gallery.FunnelMode or Gallery.NeckMode or Gallery.PyramidMode)
            {
                grown = last.Polygons[0][1].X > first.Polygons[0][1].X;
            }
            Check(text != null && hover == text && grown && !renderer.Animating &&
                renderer.HitTest(x, y) == text && renderer.SelectedPoint == null && renderer.SelectedSlice == null,
                "hover grows without moving hit target " + mode);
            renderer.LeaveHover(170, 160);
            Overlay(250);
            if (!renderer.HasHighlight || !renderer.Animating)
            {
                throw new Exception("fade interrupted");
            }

            Overlay(330);
            if (renderer.HasHighlight || renderer.Animating)
            {
                throw new Exception("animation did not stop");
            }
        }
        Gallery.Update(model, 18, 0);
        var pie = new Probe();
        renderer.Draw(pie, model, 820, 420);
        var a = pie.Swatches[0];
        var b2 = pie.Swatches[1];
        renderer.HoverAt(a.X, a.Y, 0, 160);
        renderer.HoverAt(b2.X, b2.Y, 50, 160);
        Check(Overlay(80).Sectors.Count == 4, "crossfade between rows");
        renderer.HoverAt(a.X, a.Y, 90, 160);
        Check(Overlay(260).Sectors.Count == 2 && !renderer.Animating, "reverse on quick re-entry");
        renderer.LeaveHover(270, 0);
        Check(!renderer.HasHighlight, "zero duration switches immediately");
        TestHoverHosts(model, pie.Sectors[0].Geometry);
        var series = (CircularSeries)model.Series[0];
        Check(series.HoverMode == PieHoverMode.PushOut && series.PushOutDistance == 10, "default pie hover");
        series.PushOutDistance = 17;
        var sample = new Probe();
        renderer.Draw(sample, model, 820, 420);
        var sourceSlice = sample.Sectors[0].Geometry;
        var angle = sourceSlice.StartAngle + sourceSlice.SweepAngle / 2;
        var pointer = sourceSlice.At(angle, (sourceSlice.InnerRadius + sourceSlice.OuterRadius) / 2);
        var expected = sourceSlice.At(angle, 17);
        renderer.HoverAt(pointer.X, pointer.Y, 0, 0);
        var moved = Overlay(0).Sectors.Last().Geometry;
        Check(Math.Abs(moved.X - expected.X) < .001 && Math.Abs(moved.Y - expected.Y) < .001 &&
            moved.OuterRadius == sourceSlice.OuterRadius, "push along bisector without resizing");
        var edge = moved.At(angle, moved.OuterRadius - 1);
        Check(renderer.SliceAt(edge.X, edge.Y)?.Index == 0, "pushed slice remains clickable");
        series.HoverMode = PieHoverMode.Outline;
        var copy = (CircularSeries)ChartXml.Deserialize(ChartXml.Serialize(model)).Series[0];
        Check(copy.HoverMode == PieHoverMode.Outline && copy.PushOutDistance == 17, "pie hover XML");
        renderer.Draw(new Probe(), model, 820, 420);
        renderer.HoverAt(pointer.X, pointer.Y, 0, 0);
        Check(Overlay(0).Sectors.Last().Geometry.OuterRadius > sourceSlice.OuterRadius, "legacy outline");
        series.HoverMode = PieHoverMode.None;
        renderer.Draw(new Probe(), model, 820, 420);
        Check(renderer.HoverAt(pointer.X, pointer.Y, 0, 0) != null && !renderer.HasHighlight, "tooltip without highlight");
        return;

        Probe Overlay(double now)
        {
            renderer.AdvanceHover(now);
            var p = new Probe();
            renderer.DrawHover(p);
            if (p.ClipDepth != 0)
            {
                throw new Exception("unbalanced hover clip");
            }

            return p;
        }
    }

    private static void TestHoverHosts(ChartModel model, SliceGeometry g)
    {
        const int w = 820;
        const int h = 420;
        using var wf = new MouseChart { Model = model, Width = w, Height = h, HoverDuration = 40 };
        using var bitmap = new System.Drawing.Bitmap(w, h);
        bitmap.SetResolution(96, 96);
        wf.PaintImage(bitmap);
        var wpf = new Wpf.ChartControl { Model = model, HoverDuration = 40 };
        var size = new Size(w, h);
        wpf.Measure(size);
        wpf.Arrange(new Rect(size));
        wpf.UpdateLayout();
        var p = g.At(-40, g.OuterRadius - 12);
        var outside = g.At(-40, g.OuterRadius + 2);
        Check(Colored(false), "no overlay before input");
        var label = wf.TrackPointer(p.X, p.Y);
        Check(label != null && label == wpf.TrackPointer(p.X, p.Y), "native controls resolve same tooltip");
        // Pump both UI timer types on the STA without moving the user's cursor.
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            frame.Continue = false;
        };
        timer.Start();
        Dispatcher.PushFrame(frame);
        Check(Colored(true), "both native hover timers push the slice outward");
        wf.HoverAnimationEnabled = wpf.HoverAnimationEnabled = false;
        Check(label == wf.TrackPointer(p.X, p.Y) && label == wpf.TrackPointer(p.X, p.Y) && Colored(false),
            "disabling hover preserves tooltips and clears overlay");
        wf.HoverAnimationEnabled = wpf.HoverAnimationEnabled = true;
        wf.HoverDuration = wpf.HoverDuration = 0;
        wf.TrackPointer(p.X, p.Y);
        wpf.TrackPointer(p.X, p.Y);
        Check(Colored(true), "native instant hover");
        wf.Model = wpf.Model = null;
        wpf.UpdateLayout();
        Check(Colored(false), "swapping models removes the overlay");
        return;

        bool Colored(bool expected)
        {
            wf.PaintImage(bitmap);
            var target = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            target.Render(wpf);
            var x = (int)outside.X;
            var y = (int)outside.Y;
            var bytes = new byte[4];
            target.CopyPixels(new Int32Rect(x, y, 1, 1), bytes, 4, 0);
            return (bitmap.GetPixel(x, y).R < 200) == expected && (bytes[2] < 200) == expected;
        }
    }

    private static void HoverPreview()
    {
        const int w = 760;
        const int h = 392;
        Directory.CreateDirectory("artifacts/hover");
        var frame = 0;
        foreach (var mode in new[] { 2, 18 })
        {
            var model = new ChartModel();
            Gallery.Update(model, mode, 0);
            var renderer = new ChartRenderer();
            var probe = new Probe();
            renderer.Draw(probe, model, w, h);
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                renderer.Draw(new Wpf.WpfCanvas(dc, 1), model, w, h);
            }

            var targets = mode == 18 ? probe.Swatches.Take(4).ToArray()
                : new[] { 2, 4, 24, 28 }.Select(i =>
                {
                    var b = probe.Shapes[i].Bounds;
                    return (X: b.X + b.Width / 2, Y: b.Y + b.Height / 2);
                }).ToArray();
            for (var f = 0; f < 80; f++)
            {
                if (f >= 5 && f < 69 && (f - 5) % 16 == 0)
                {
                    var p = targets[(f - 5) / 16];
                    renderer.HoverAt(p.X, p.Y, f * 40, 160);
                }
                if (f == 69)
                {
                    renderer.LeaveHover(f * 40, 160);
                }

                renderer.AdvanceHover(f * 40);
                var scene = new DrawingVisual();
                using (var dc = scene.RenderOpen())
                {
                    dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, w, h));
                    dc.DrawDrawing(visual.Drawing);
                    renderer.DrawHover(new Wpf.WpfCanvas(dc, 1));
                }
                var bitmap = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(scene);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using var file = File.Create($"artifacts/hover/{frame++:000}.png");
                encoder.Save(file);
            }
        }
    }
}
