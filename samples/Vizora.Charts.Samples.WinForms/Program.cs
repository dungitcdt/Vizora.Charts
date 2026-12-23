using System;
using System.Drawing;
using System.Windows.Forms;

using Vizora.Charts.WinForms;

namespace Vizora.Charts.Samples.WinForms;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new DemoForm());
    }
}

public sealed class DemoForm : Form
{
    public SampleNavigator Navigator
    {
        get;
    } = new("WinForms");
    private readonly Button[] tabs = new Button[4];

    public void ShowProperties() => tabs[1].PerformClick();

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.F))
        {
            Navigator.FindSample();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    public DemoForm()
    {
        SuspendLayout();
        Text = "Vizora.Charts  /  WinForms";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1240, 730);
        MinimumSize = new Size(900, 555);
        Font = new Font("Segoe UI", 9.5f);
        var ink = Color.FromArgb(24, 41, 67);
        var accent = Color.FromArgb(41, 86, 205);
        var muted = Color.FromArgb(83, 105, 132);
        BackColor = Color.FromArgb(241, 245, 250);
        ForeColor = ink;

        var shell = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 272));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        shell.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var mode = Navigator;
        mode.Dock = DockStyle.Fill;
        mode.Margin = Padding.Empty;
        shell.Controls.Add(mode, 0, 0);
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Margin = Padding.Empty,
            Padding = new Padding(20, 14, 20, 8)
        };
        shell.Controls.Add(layout, 1, 0);
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var legend = new DemoLegend();
        var model = new ChartModel { Legend = legend };
        var chart = new ChartControl
        {
            Model = model,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            MinimumSize = new Size(0, 170)
        };
        var heading = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = 1,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };
        heading.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        heading.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var titles = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 14)
        };
        titles.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var route = new Label { AutoSize = true, ForeColor = muted, UseMnemonic = false };
        var title = new Label
        {
            AutoSize = true,
            UseMnemonic = false,
            Font = new Font("Segoe UI Semibold", 15),
            Margin = new Padding(0, 2, 0, 0)
        };
        titles.Controls.Add(route, 0, 0);
        titles.Controls.Add(title, 0, 1);
        heading.Controls.Add(titles, 0, 0);
        var revision = 0;
        var outside = new CheckBox { Text = "Nhãn ngoài", AutoSize = true, Anchor = AnchorStyles.None };
        var lines = new CheckBox { Text = "Đường nối", AutoSize = true, Checked = true, Anchor = AnchorStyles.None };
        var update = ActionButton("Đổi dữ liệu");
        update.FlatAppearance.BorderSize = 0;
        update.BackColor = Color.FromArgb(46, 87, 195);
        update.ForeColor = Color.White;
        var dark = new CheckBox { Text = "Tối", AutoSize = true };
        var animation = new CheckBox { Text = "Rê chuột", AutoSize = true, Checked = true };
        animation.CheckedChanged += (_, _) => chart.HoverAnimationEnabled = animation.Checked;

        var inspector = new SeriesInspector { Dock = DockStyle.Fill, Margin = new Padding(10, 0, 0, 0) };
        var options = LegendToolbar(legend, out var syncLegend);
        inspector.SetDark(false);
        var snapping = new ChoiceBox
        {
            Name = "Snapping",
            AccessibleName = "Pixel Snapping",
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        snapping.Items.AddRange(Enum.GetNames(typeof(PixelSnappingMode)));
        snapping.SelectedItem = model.PixelSnapping.ToString();
        var design = ActionButton("Thiết kế...", OpenDesigner);
        var commands = Toolbar(dark, design, update);
        commands.Dock = DockStyle.None;
        commands.Anchor = AnchorStyles.Right;
        commands.WrapContents = false;
        update.Margin = new Padding(0, 3, 0, 3);
        heading.Controls.Add(commands, 1, 0);
        layout.Controls.Add(heading, 0, 0);
        var zoom = new Label { AutoSize = true, TextAlign = ContentAlignment.MiddleCenter };
        var minus = ActionButton("−", () => chart.Zoom(.8));
        var plus = ActionButton("+", () => chart.Zoom(1.25));
        var reset = ActionButton("Đặt lại", () => chart.ResetView());
        var clear = ActionButton("Bỏ chọn", chart.ClearSelection);
        var replay = ActionButton("Phát lại", chart.ReplayAnimation);
        var motion = new CheckBox { Text = "Chuyển động", AutoSize = true, Checked = true };
        motion.CheckedChanged += (_, _) => chart.AnimationEnabled = replay.Enabled = motion.Checked;

        var svg = ActionButton("Xuất SVG", () => ExportDialog.Save(model, false));
        var pdf = ActionButton("Xuất PDF", () => ExportDialog.Save(model, true));
        var actions = Toolbar(replay, clear, minus, zoom, plus, reset, outside, lines, svg, pdf);
        actions.BackColor = Color.White;
        actions.Padding = new Padding(14, 7, 8, 7);
        actions.Margin = Padding.Empty;
        outside.CheckedChanged += (_, _) => RefreshLabels();
        lines.CheckedChanged += (_, _) => RefreshLabels();
        chart.ViewChanged += (_, _) => RefreshZoom();
        var hint = new Label
        {
            Text = Gallery.Hint,
            Dock = DockStyle.Fill,
            AutoSize = true,
            UseMnemonic = false,
            Margin = new Padding(0, 10, 0, 0),
            ForeColor = Color.FromArgb(83, 105, 129)
        };

        var effects = Toolbar(motion, animation, new Label { Text = "Pixel Snapping", AutoSize = true }, snapping);
        foreach (var panel in new[] { options, effects })
        {
            panel.Visible = false;
            panel.Padding = new Padding(16, 8, 8, 8);
            panel.Margin = Padding.Empty;
            panel.BackColor = Color.White;
        }
        var tools = new TableLayoutPanel
        {
            ColumnCount = 1,
            RowCount = 2,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };
        tools.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        tools.Controls.Add(options, 0, 0);
        tools.Controls.Add(effects, 0, 1);
        layout.Controls.Add(tools, 0, 2);
        var menu = new ContextMenuStrip();
        chart.ContextMenuStrip = menu;
        chart.Disposed += (_, _) => menu.Dispose();
        menu.Items.Add("Thiết kế...", null, (_, _) => OpenDesigner());
        menu.Items.Add("Xuất SVG...", null, (_, _) => ExportDialog.Save(model, false));
        menu.Items.Add("Xuất PDF...", null, (_, _) => ExportDialog.Save(model, true));
        void OpenDesigner()
        {
            if (chart.ShowDesigner() == null)
            {
                return;
            }

            syncLegend();
            snapping.SelectedItem = model.PixelSnapping.ToString();
            inspector.Bind(model, true);
            if (model.Theme == ChartTheme.Light || model.Theme == ChartTheme.Dark)
            {
                dark.Checked = model.Theme == ChartTheme.Dark;
            }

            if (model.Series.Count == 1 && model.Series[0] is CircularSeries pie && pie is not GaugeSeries)
            {
                var leaders = pie.ShowLeaderLines;
                outside.Checked = pie.LabelPosition == PieLabelPosition.Outside;
                lines.Checked = leaders;
            }
        }
        var preview = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            RowCount = 1,
            ColumnCount = 2,
            BackColor = Color.White,
            Padding = new Padding(8, 6, 8, 0)
        };
        preview.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        preview.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 0));
        preview.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        chart.Name = "Plot";
        var detail = new ChartModel();
        snapping.SelectedIndexChanged += (_, _) =>
        {
            if (snapping.SelectedItem is string choice)
            {
                detail.PixelSnapping = model.PixelSnapping = (PixelSnappingMode)Enum.Parse(typeof(PixelSnappingMode), choice);
            }
        };
        var secondary = new ChartControl { Name = "Detail", Dock = DockStyle.Fill, Model = detail, Visible = false };
        var range = new RangePanel { Dock = DockStyle.Fill, Visible = false };
        var plots = new TableLayoutPanel
        {
            ColumnCount = 2,
            RowCount = 2,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };
        plots.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        plots.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 0));
        plots.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        plots.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        plots.Controls.Add(chart, 0, 0);
        plots.Controls.Add(secondary, 1, 0);
        plots.Controls.Add(range, 0, 1);
        plots.SetColumnSpan(range, 2);
        preview.Controls.Add(plots, 0, 0);
        ChartLink? link = null;
        chart.Disposed += (_, _) => link?.Dispose();
        motion.CheckedChanged += (_, _) => secondary.AnimationEnabled = motion.Checked;
        animation.CheckedChanged += (_, _) => secondary.HoverAnimationEnabled = animation.Checked;

        void RefreshAnalysis()
        {
            link?.Dispose();
            link = null;
            var linked = mode.SelectedIndex == Gallery.LinkedMode;
            plots.ColumnStyles[0].Width = linked ? 55 : 100;
            plots.ColumnStyles[1].Width = linked ? 45 : 0;
            secondary.Visible = linked;
            if (linked)
            {
                link = new ChartLink(chart, detail, (target, point) => Gallery.Detail(model, target, point));
            }
            range.Visible = mode.SelectedIndex == Gallery.SelectorMode;
            range.Bind(mode.SelectedIndex == Gallery.SelectorMode ? model : null);
            svg.Visible = pdf.Visible = mode.SelectedIndex == Gallery.ExportMode;
        }
        preview.Controls.Add(inspector, 1, 0);
        inspector.Visible = false;
        layout.Controls.Add(preview, 0, 3);
        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            ColumnCount = 1,
            RowCount = 2,
            Margin = Padding.Empty
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.Controls.Add(actions, 0, 0);
        footer.Controls.Add(hint, 0, 1);
        layout.Controls.Add(footer, 0, 4);
        var tabBar = Toolbar();
        tabBar.Margin = Padding.Empty;
        tabBar.Padding = new Padding(10, 3, 6, 0);
        tabBar.BackColor = Color.White;
        var activeTab = 0;
        var names = new[] { "Xem trước", "Thuộc tính", "Chú thích", "Hiệu ứng" };
        for (var i = 0; i < names.Length; i++)
        {
            var tab = i;
            var button = tabs[i] = ActionButton(names[i], () => ChangeTab(tab));
            button.Margin = new Padding(2, 0, 2, 0);
            button.Padding = new Padding(9, 7, 9, 7);
            button.FlatAppearance.BorderSize = 0;
            button.Name = "ToolTab" + i;
            button.Paint += (_, e) =>
            {
                if (activeTab == tab)
                {
                    using var brush = new SolidBrush(button.ForeColor);
                    e.Graphics.FillRectangle(brush, 0, button.Height - 3, button.Width, 3);
                }
            };
            tabBar.Controls.Add(button);
        }
        layout.Controls.Add(tabBar, 0, 1);
        void ChangeTab(int index)
        {
            activeTab = index;
            layout.SuspendLayout();
            options.Visible = index == 2;
            effects.Visible = index == 3;
            inspector.Visible = index == 1;
            preview.ColumnStyles[1].Width = index == 1 ? LogicalToDeviceUnits(282) : 0;
            for (var i = 0; i < tabs.Length; i++)
            {
                tabs[i].ForeColor = i == index ? (dark.Checked ? Color.LightSkyBlue : accent)
                    : dark.Checked ? Color.LightSteelBlue : muted;
                tabs[i].Invalidate();
            }
            layout.ResumeLayout(true);
        }
        Controls.Add(shell);
        ChangeTab(0);

        model.DrillThrough += info =>
        {
            if (mode.SelectedIndex == Gallery.DrillMode)
            {
                MessageBox.Show(this, Gallery.Detail(info), "Chi tiết doanh thu mẫu");
            }
        };
        chart.SelectionChanged += (_, _) => hint.Text = chart.SelectedPoint?.Tooltip ?? chart.SelectedSlice?.Tooltip ?? Gallery.GetHint(mode.SelectedIndex);
        dark.CheckedChanged += (_, _) =>
        {
            detail.Theme = model.Theme = dark.Checked ? ChartTheme.Dark : ChartTheme.Light;
            BackColor = dark.Checked ? Color.FromArgb(11, 20, 35) : Color.FromArgb(241, 245, 250);
            ForeColor = dark.Checked ? Color.WhiteSmoke : Color.FromArgb(23, 45, 71);
            hint.ForeColor = dark.Checked ? Color.LightSteelBlue : Color.FromArgb(83, 105, 129);

            route.ForeColor = hint.ForeColor;
            var surface = dark.Checked ? Color.FromArgb(20, 32, 51) : Color.White;
            foreach (var panel in new Control[] { tabBar, preview, effects, options, actions })
            {
                panel.BackColor = surface;
                foreach (Control child in panel.Controls)
                {
                    if (child is Button button)
                    {
                        button.BackColor = surface;
                        button.ForeColor = ForeColor;
                    }
                }
            }
            design.BackColor = surface;
            design.ForeColor = ForeColor;
            inspector.SetDark(dark.Checked);
            ChangeTab(activeTab);
            chart.Focus();
        };
        mode.SampleChanged += (_, _) =>
        {
            title.Text = Gallery.Modes[mode.SelectedIndex];
            route.Text = mode.SectionTitle + "   /   " + mode.GroupTitle;
            ChangeTab(mode.SelectedIndex is Gallery.PivotMode or Gallery.DataSourceMode ? 1 : 0);
            hint.Text = Gallery.GetHint(mode.SelectedIndex);
            link?.Dispose();
            Gallery.Update(model, mode.SelectedIndex, revision);
            RefreshAnalysis();
            inspector.Bind(model);
            RefreshLabels();
            chart.ReplayAnimation();
            RefreshZoom();
        };

        update.Click += (_, _) => UpdateData();
        mode.SelectedIndex = Gallery.DefaultMode;
        Shown += (_, _) =>
        {
            layout.PerformLayout();
            Navigator.RevealSelection();
            chart.Focus();
        };
        ResumeLayout(true);

        void UpdateData()
        {
            Gallery.UpdateData(model, mode.SelectedIndex, ++revision);
            RefreshAnalysis();
            RefreshLabels();
        }

        void RefreshLabels()
        {
            var pie = Gallery.SetPieLabels(model, outside.Checked, lines.Checked);
            outside.Visible = lines.Visible = pie;
            lines.Enabled = outside.Checked;
        }

        Button ActionButton(string text, Action? action = null)
        {
            var button = new Button
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Text = text,
                Padding = new Padding(8, 3, 8, 3),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(190, 204, 222);
            button.Cursor = Cursors.Hand;
            button.Click += (_, _) =>
            {
                action?.Invoke();
                chart.Focus();
            };
            return button;
        }

        void RefreshZoom()
        {
            var axes = Gallery.SupportsZoom(mode.SelectedIndex);
            zoom.Text = axes ? $"{chart.ZoomFactor * 100:0}%" : "—";
            minus.Enabled = reset.Enabled = axes && chart.ZoomFactor > 1;
            plus.Enabled = axes && chart.ZoomFactor < 32;
        }
    }

    private static FlowLayoutPanel LegendToolbar(DemoLegend legend, out Action sync)
    {
        var show = new CheckBox { Text = "Chú thích", AutoSize = true, Checked = true };
        var position = Choice("Vị trí", DemoLegend.Positions, 0, i => legend.Position = (LegendPosition)i);
        var font = Choice("Phông chữ", DemoLegend.Fonts, 0, legend.SelectFont);
        var size = Choice("Cỡ chữ", DemoLegend.Sizes, 0, legend.SelectSize);
        var bold = new CheckBox { Text = "Đậm", AutoSize = true };
        var italic = new CheckBox { Text = "Nghiêng", AutoSize = true };
        var custom = new CheckBox { Text = "Mẫu riêng", AutoSize = true };
        var row = Toolbar(show, position, font, size, bold, italic, custom);
        show.CheckedChanged += (_, _) =>
        {
            legend.Visible = show.Checked;
            foreach (Control child in row.Controls)
            {
                if (child != show)
                {
                    child.Enabled = show.Checked;
                }
            }
        };
        bold.CheckedChanged += (_, _) => legend.Bold = bold.Checked;
        italic.CheckedChanged += (_, _) => legend.Italic = italic.Checked;
        custom.CheckedChanged += (_, _) => legend.Custom = custom.Checked;
        sync = () =>
        {
            show.Checked = legend.Visible;
            position.SelectedIndex = (int)legend.Position;
            font.SelectedIndex = legend.FontFamily == "" ? 0 : Array.IndexOf(DemoLegend.Fonts, legend.FontFamily);
            size.SelectedIndex = legend.FontSize == 0 ? 0 : Array.IndexOf(DemoLegend.Sizes, legend.FontSize.ToString());
            bold.Checked = legend.Bold;
            italic.Checked = legend.Italic;
        };
        return row;

        static ComboBox Choice(string label, string[] items, int index, Action<int> changed)
        {
            var box = new ChoiceBox { AccessibleName = label, DropDownStyle = ComboBoxStyle.DropDownList };
            box.Items.AddRange(items);
            box.SelectedIndex = index;
            box.SelectedIndexChanged += (_, _) =>
            {
                if (box.SelectedIndex >= 0)
                {
                    changed(box.SelectedIndex);
                }
            };
            return box;
        }
    }

    private static FlowLayoutPanel Toolbar(params Control[] controls)
    {
        var row = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
            WrapContents = true,
            Margin = new Padding(0, 0, 0, 8)
        };
        foreach (var control in controls)
        {
            control.Anchor = AnchorStyles.None;
            control.Margin = new Padding(0, 3, 10, 3);
        }
        row.Controls.AddRange(controls);
        return row;
    }

    // A native ComboBox sizes its height to the font, but not its width to the items.
    private sealed class ChoiceBox : ComboBox
    {
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            FitItems();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            FitItems();
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            FitItems();
        }

        private void FitItems()
        {
            if (!IsHandleCreated)
            {
                return;
            }

            var longest = 0;
            foreach (var item in Items)
            {
                longest = Math.Max(longest, TextRenderer.MeasureText(GetItemText(item), Font).Width);
            }

            Width = longest + SystemInformation.VerticalScrollBarWidth + Font.Height;
        }
    }
}
