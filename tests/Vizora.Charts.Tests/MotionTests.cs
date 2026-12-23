using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Vizora.Charts.Samples;
using Forms = System.Windows.Forms;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestMotion()
    {
        TestGdiMotionFrames();
        foreach (var mode in Enumerable.Range(0, Gallery.Modes.Length))
        {
            var model = new ChartModel();
            var renderer = new ChartRenderer();
            var motion = new ChartMotion();
            Gallery.Update(model, mode, 0);
            var revision = model.Revision;
            Frame(0);
            var middle = Frame(300);
            if (mode == 18 || mode == 19)
            {
                Check(Math.Abs(middle.Sectors.Sum(s => s.Geometry.SweepAngle) - 180) < .001, "half sweep " + mode);
            }

            var started = motion.Running;
            var result = Frame(600);
            var direct = new Probe();
            renderer.Draw(direct, model, 800, 420);
            Check(started == (mode != 22) && !motion.Running && model.Revision == revision &&
                result.Segments == direct.Segments && result.Shapes.SequenceEqual(direct.Shapes) &&
                result.Sectors.SequenceEqual(direct.Sectors) && result.Labels.SequenceEqual(direct.Labels) &&
                result.Polygons.SelectMany(x => x).SequenceEqual(direct.Polygons.SelectMany(x => x)),
                "initial animation matches final layout " + mode);
            Gallery.Update(model, mode, 1);
            Frame(800);
            Frame(1000);
            var updating = motion.Running;
            Frame(1200);
            var fromEmpty = motion.Running;
            Frame(1400);
            Check(updating && fromEmpty == (mode == 22) && !motion.Running, "data animation " + mode);
            continue;

            Probe Frame(double time)
            {
                var p = new Probe();
                motion.Render(renderer, p, model, 800, 420, true, 600, 400, time);
                if (p.ClipDepth != 0 || p.LastAlpha != 1)
                {
                    throw new Exception("Canvas state " + mode);
                }

                return p;
            }
        }

        var chart = new ChartModel();
        var bars = new ColumnSeries();
        var player = new ChartMotion();
        var plot = new ChartRenderer();
        bars.Items = Values(20);
        chart.Series.Add(bars);

        var start = Height(0);
        var half = Height(300);
        var old = Height(600);
        Check(start == 0 && old > 0 && Near(half, old / 2), "column grows from baseline");
        var points = Values(60);
        bars.Items = points;
        Check(Near(Height(800), old) && Near(Height(1000), old * 2), "interpolated Items replacement");
        points[0] = new ChartPoint("A", 80);
        chart.Refresh();
        Check(Near(Height(1010), old * 2) && Near(Height(1410), old * 4), "retarget in-flight frame after Refresh");
        chart.Title = "Caption";
        Height(1700);
        Check(!player.Running && Height(1710, 850) > 0 && !player.Running, "resize and title skip animation");
        chart.Title = "";
        player.Replay();
        Check(Height(1900) == 0 && player.Running, "explicit replay");
        bars.Items = Values(20);
        Check(Near(Height(1920, update: 0), old) && !player.Running, "disable data animation");
        player.Clear();
        Check(Near(Height(2100, initial: 0), old) && !player.Running, "disable entrance");
        return;

        ChartPoint[] Values(double value) => new[] { new ChartPoint("A", value), new ChartPoint("B", 100) };

        double Height(int ms, int w = 800, int initial = 600, int update = 400)
        {
            var p = new Probe();
            player.Render(plot, p, chart, w, 420, true, initial, update, ms);
            return p.Shapes.FirstOrDefault().Bounds.Height;
        }

        bool Near(double a, double b) => Math.Abs(a - b) < .0001;
    }

    private static void TestGdiMotionFrames()
    {
        using var bitmap = new System.Drawing.Bitmap(800, 420);
        using var graphics = System.Drawing.Graphics.FromImage(bitmap);
        var canvas = new WinForms.GdiCanvas(graphics);
        foreach (var mode in Enumerable.Range(0, Gallery.Modes.Length))
        {
            var model = new ChartModel();
            Gallery.Update(model, mode, 0);
            var renderer = new ChartRenderer();
            var motion = new ChartMotion();
            foreach (var ms in new[] { 0, .0001, .001, .01, .1, 1, 16, 320, 650 })
            {
                Paint(ms);
            }

            Gallery.Update(model, mode, 1);
            Paint(700);
            Paint(890);
            Paint(1080);
            continue;
            void Paint(double ms) => motion.Render(renderer, canvas, model, 800, 420, true, 650, 380, ms);
        }
        Check(true, "GDI+ subpixel and update frames in all demo modes");
    }

    private static void TestMotionHosts()
    {
        // Report UI thread failures to the test runner without opening a modal error dialog.
        Forms.Application.SetUnhandledExceptionMode(Forms.UnhandledExceptionMode.CatchException);
        Forms.Application.ThreadException += (_, e) =>
        {
            Console.Error.WriteLine(e.Exception);
            Environment.Exit(1);
        };
        using var form = new Samples.WinForms.DemoForm { ShowInTaskbar = false, Opacity = 0 };
        var window = new Samples.Wpf.MainWindow { ShowActivated = false, ShowInTaskbar = false, Opacity = 0 };
        var forms = Descendants(form).OfType<WinForms.ChartControl>().Single(c => c.Name == "Plot");
        var wpf = (Wpf.ChartControl)window.FindName("Plot");

        forms.InitialAnimationDuration = wpf.InitialAnimationDuration = 1200;
        forms.UpdateAnimationDuration = wpf.UpdateAnimationDuration = 600;
        Exercise("WinForms", () => forms.IsAnimating, form.Show,
            () => Click("Đổi dữ liệu"), () => Click("Phát lại"),
            () =>
            {
                Descendants(form).OfType<Forms.CheckBox>().Single(b => b.Text == "Chuyển động").Checked = false;
                form.Size = form.MinimumSize;
                var selector = form.Navigator;
                var tree = Descendants(selector).OfType<Forms.TreeView>().Single();
                Check(tree.Nodes.Count > 0 && tree.SelectedNode.Tag is int, "Tree opens on active example");
                Check(tree.SelectedNode.IsVisible, "Active sample visible on startup");
                var query = Descendants(selector).OfType<Forms.TextBox>().Single(c => c.Name == "SearchSamples");
                query.Text = "duong dong";
                var match = tree.Nodes.Cast<Forms.TreeNode>().SelectMany(n => n.Nodes.Cast<Forms.TreeNode>()).Single();
                Check(Equals(match.Tag, Gallery.ExploreMode), "Accent-free search across tabs");
                tree.SelectedNode = match;
                query.Clear();
                Check(selector.SelectedIndex == Gallery.ExploreMode && tree.Nodes.Count == 4, "Search retains feature selection");
                Descendants(selector).OfType<Forms.Button>().Single(b => b.Name == "CatalogTab0").PerformClick();
                Check(tree.Nodes.Count == 13, "Return to chart groups");
                selector.SelectedIndex = Gallery.DefaultMode;
                Click("Hiệu ứng");
                var snapping = Descendants(form).OfType<Forms.ComboBox>().Single(c => c.Name == "Snapping");
                foreach (var mode in new[] { PixelSnappingMode.None, PixelSnappingMode.Always, PixelSnappingMode.Auto })
                {
                    snapping.SelectedItem = mode.ToString();
                    Check(snapping.Visible && forms.PixelSnapping == mode, "WinForms demo snapping " + mode);
                }
                Click("Xem trước");
                CheckToolbar();
                selector.SelectedIndex = 20;
                var outside = Descendants(form).OfType<Forms.CheckBox>().Single(c => c.Text == "Nhãn ngoài");
                var lines = Descendants(form).OfType<Forms.CheckBox>().Single(c => c.Text == "Đường nối");
                outside.Checked = true;
                Check(outside.Visible && lines.Visible && lines.Enabled, "Pie label options available");
                CheckToolbar();
                selector.SelectedIndex = Gallery.ExportMode;
                CheckToolbar();
                selector.SelectedIndex = Gallery.LinkedMode;
                Pump(120);
                var detail = Descendants(form).OfType<WinForms.ChartControl>().Single(c => c.Name == "Detail");
                Check(detail.Visible && forms.Execute(ChartCommand.Next) && detail.Model!.Title.Contains("Q1"),
                    "WinForms linked detail follows selection");
                forms.ClearSelection();
                Check(detail.Model!.Title.Contains("Cả năm"), "WinForms linked detail resets");
                selector.SelectedIndex = Gallery.SelectorMode;
                Pump(100);
                CheckRange(Descendants(form).OfType<RangePanel>().Single(), forms.Model!, "WinForms");
                selector.SelectedIndex = Gallery.GroupedColumnsMode;
                CheckGroupedColumns(forms.Model!, "WinForms");
                selector.SelectedIndex = Gallery.DataSourceMode;
                CheckTable(form, forms.Model!, "WinForms");
                selector.SelectedIndex = Gallery.PivotMode;
                CheckPivotTable(form, forms.Model!, "WinForms");

                void CheckToolbar()
                {
                    var rows = Descendants(form).OfType<Forms.FlowLayoutPanel>();
                    Check(rows.All(row => row.Controls.Cast<Forms.Control>()
                        .Where(control => control.Visible)
                        .All(control => row.ClientRectangle.Contains(control.Bounds))),
                        $"WinForms toolbar fits at minimum size for mode {selector.SelectedIndex}");
                }
            },
            form.Close);
        Exercise("WPF", () => wpf.IsAnimating, window.Show,
            () => Gallery.Update(window.Chart, 2, 1), wpf.ReplayAnimation,
            () =>
            {
                ((System.Windows.Controls.CheckBox)window.FindName("Motion")).IsChecked = false;
                var wpfTree = Descendants(window.Navigator).OfType<Forms.TreeView>().Single();
                Check(wpfTree.SelectedNode.IsVisible, "WPF active sample visible on startup");
                ((System.Windows.Controls.RadioButton)window.FindName("EffectsTab")).IsChecked = true;
                var snapping = (System.Windows.Controls.ComboBox)window.FindName("Snapping");
                foreach (var mode in new[] { PixelSnappingMode.None, PixelSnappingMode.Always, PixelSnappingMode.Auto })
                {
                    snapping.SelectedItem = mode;
                    window.UpdateLayout();
                    Check(snapping.IsVisible && wpf.PixelSnapping == mode, "WPF demo snapping " + mode);
                }
                window.Navigator.SelectedIndex = Gallery.LinkedMode;
                Pump(120);
                var detail = (Wpf.ChartControl)window.FindName("Detail");
                Check(detail.IsVisible && wpf.Execute(ChartCommand.Next) && detail.Model!.Title.Contains("Q1"),
                    "WPF linked detail follows selection");
                wpf.ClearSelection();
                Check(detail.Model!.Title.Contains("Cả năm"), "WPF linked detail resets");
                window.Navigator.SelectedIndex = Gallery.SelectorMode;
                Pump(100);
                var rangeHost = (System.Windows.Forms.Integration.WindowsFormsHost)window.FindName("RangeHost");
                CheckRange((RangePanel)rangeHost.Child, window.Chart, "WPF");
                window.Navigator.SelectedIndex = Gallery.GroupedColumnsMode;
                window.UpdateLayout();
                CheckGroupedColumns(window.Chart, "WPF");
                window.Navigator.SelectedIndex = Gallery.DataSourceMode;
                window.UpdateLayout();
                var host = (System.Windows.Forms.Integration.WindowsFormsHost)window.FindName("InspectorHost");
                CheckTable(host.Child, window.Chart, "WPF");
                window.Navigator.SelectedIndex = Gallery.PivotMode;
                window.UpdateLayout();
                CheckPivotTable(host.Child, window.Chart, "WPF");
            },
            window.Close);
        return;

        void CheckRange(RangePanel panel, ChartModel model, string name)
        {
            var sliders = panel.Controls.OfType<Forms.TrackBar>().ToArray();
            Check(panel.Visible && sliders.All(s => s.Width > 30 && s.Height > 10), name + " range selector visible");
            sliders[0].Value = 3;
            sliders[1].Value = 9;
            Check(model.Series[0].Items.Count == 7, name + " range selector endpoints inclusive");
            panel.Controls.OfType<Forms.Button>().Single().PerformClick();
            Check(model.Series[0].Items.Count == 36, name + " range selector reset");
        }

        void CheckGroupedColumns(ChartModel model, string name)
        {
            Check(model.Series.Count == 4 && model.Series.All(series =>
                series is ColumnSeries { Axis: ValueAxis.Primary, Stacking: StackMode.None } &&
                series.Items.Count == 6), name + " four unstacked series on the left axis");

            var probe = new Probe();
            var renderer = new ChartRenderer();
            renderer.Draw(probe, model, 900, 450);
            var bars = probe.Shapes.OrderBy(shape => shape.Bounds.X).ToArray();
            Check(bars.Length == 24, name + " six groups of four columns");
            for (var i = 0; i < bars.Length; i++)
            {
                var series = model.Series[i % 4];
                var bounds = bars[i].Bounds;
                var tooltip = renderer.HitTest(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
                var previous = i == 0 ? default : bars[i - 1].Bounds;
                Check(previous.X + previous.Width <= bounds.X && bars[i].Color == series.Color &&
                    tooltip?.Contains(series.Name) == true && tooltip.Contains($"T{i / 4 + 1}"),
                    $"{name} grouped column {i + 1} position, color and tooltip");
            }
        }

        void CheckPivotTable(Forms.Control root, ChartModel model, string name)
        {
            var toggle = Descendants(root).OfType<Forms.Button>().Single(b => b.Name == "EditData");
            toggle.PerformClick();
            var rows = Descendants(root).OfType<Forms.DataGridView>().Single(g => g.Name == "SourceRows");
            rows.CurrentCell = rows.Rows[0].Cells["Sales"];
            rows.CurrentCell.Value = 68m;
            rows.CurrentCell = rows.Rows[1].Cells["Sales"];
            Check(model.DisplaySeries.Count == 3 && model.DisplaySeries[0].Items[0].Y == 100,
                name + " pivot updates duplicate keys from the live grid");
            toggle.PerformClick();
        }

        void CheckTable(Forms.Control root, ChartModel model, string name)
        {
            var toggle = Descendants(root).OfType<Forms.Button>().Single(b => b.Name == "EditData");
            toggle.PerformClick();
            var rows = Descendants(root).OfType<Forms.DataGridView>().Single(g => g.Name == "SourceRows");
            Check(rows.Visible && rows.Rows.Count >= 6, name + " source grid opens");
            rows.CurrentCell = rows.Rows[0].Cells["Sales"];
            rows.CurrentCell.Value = 177m;
            rows.CurrentCell = rows.Rows[1].Cells["Sales"];
            Check(model.Series[0].Items[0].Y == 177 && model.Series[1].Items[0].Y == 80,
                name + " live grid edits");
            toggle.PerformClick();
            Check(!rows.Visible, name + " property grid restored");
        }

        void Pump(int ms)
        {
            if (form.Visible)
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                do
                {
                    Forms.Application.DoEvents();
                    forms.Update();
                    System.Threading.Thread.Sleep(10);
                } while (clock.ElapsedMilliseconds < ms);
                return;
            }
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(ms) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                frame.Continue = false;
            };
            timer.Start();
            Dispatcher.PushFrame(frame);
        }

        void Exercise(string name, Func<bool> running, Action show, Action update, Action replay, Action disable, Action close)
        {
            try
            {
                show();
                CheckRunning(true, "first show");
                Pump(1300);
                CheckRunning(false, "entrance finished");
                update();
                CheckRunning(true, "new data");
                Pump(650);
                CheckRunning(false, "update finished");
                replay();
                CheckRunning(true, "replay");
                disable();
                CheckRunning(false, "disabled");
            }
            finally
            {
                close();
            }
            Check(!running(), name + " closed");
            return;

            void CheckRunning(bool state, string step)
            {
                Pump(150);
                Check(running() == state, name + " " + step);
            }
        }

        void Click(string label) => Descendants(form).OfType<Forms.Button>().Single(b => b.Text == label).PerformClick();
    }

    private static void MotionPreview()
    {
        Directory.CreateDirectory("artifacts/motion");
        const int width = 760;
        const int height = 392;
        var index = 0;
        foreach (var mode in new[] { 2, 18 })
        {
            var model = new ChartModel();
            Gallery.Update(model, mode, 0);
            var motion = new ChartMotion();
            var renderer = new ChartRenderer();
            for (var frame = 0; frame < 75; frame++)
            {
                if (frame == 31 || frame == 52)
                {
                    Gallery.Update(model, mode, frame == 31 ? 1 : 2);
                }

                var scene = new DrawingVisual();
                using (var dc = scene.RenderOpen())
                {
                    dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, width, height));
                    motion.Render(renderer, new Wpf.WpfCanvas(dc, 1), model, width, height, true, 650, 380, frame * 40);
                }
                var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(scene);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using var file = File.Create($"artifacts/motion/{index++:000}.png");
                encoder.Save(file);
            }
        }
    }
}
