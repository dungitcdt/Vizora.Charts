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
    public DemoForm()
    {
        SuspendLayout();
        Text = "Vizora.Charts  /  WinForms";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1180, 660);
        MinimumSize = new Size(700, 400);
        BackColor = Color.FromArgb(241, 245, 250);
        ForeColor = Color.FromArgb(23, 45, 71);
        Font = new Font("Segoe UI", 9);
        Padding = new Padding(22, 18, 22, 12);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5
        };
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
            Model = model, Dock = DockStyle.Fill, Margin = Padding.Empty, MinimumSize = new Size(0, 240)
        };
        var brand = new Label
        {
            Text = "Vizora.Charts", Font = new Font("Segoe UI", 13, FontStyle.Bold), AutoSize = true
        };
        var mode = new ChoiceBox { Name = "Mode", DropDownStyle = ComboBoxStyle.DropDownList };
        mode.Items.AddRange(Gallery.Modes);
        var revision = 0;
        var outside = new CheckBox { Text = "Nhãn ngoài", AutoSize = true, Anchor = AnchorStyles.None };
        var lines = new CheckBox { Text = "Đường nối", AutoSize = true, Checked = true, Anchor = AnchorStyles.None };
        var update = ActionButton("Đổi dữ liệu", UpdateData);
        update.FlatAppearance.BorderSize = 0;
        update.BackColor = Color.FromArgb(46, 87, 195);
        update.ForeColor = Color.White;
        var dark = new CheckBox { Text = "Tối", AutoSize = true };
        var animation = new CheckBox { Text = "Rê chuột", AutoSize = true, Checked = true };
        animation.CheckedChanged += (_, _) => chart.HoverAnimationEnabled = animation.Checked;
        var header = Toolbar(brand, mode, update, dark, animation);

        var zoom = new Label { AutoSize = true, TextAlign = ContentAlignment.MiddleCenter };
        var minus = ActionButton("−", () => chart.Zoom(.8));
        var plus = ActionButton("+", () => chart.Zoom(1.25));
        var reset = ActionButton("Đặt lại", () => chart.ResetView());
        var clear = ActionButton("Bỏ chọn", chart.ClearSelection);
        var replay = ActionButton("Phát lại", chart.ReplayAnimation);
        var motion = new CheckBox { Text = "Chuyển động", AutoSize = true, Checked = true };
        motion.CheckedChanged += (_, _) => chart.AnimationEnabled = replay.Enabled = motion.Checked;
        var inspector = new SeriesInspector { Dock = DockStyle.Fill, Margin = new Padding(10, 0, 0, 0) };
        var properties = new CheckBox { Text = "Thuộc tính", AutoSize = true, Checked = true };
        var actions = Toolbar(minus, zoom, plus, reset, clear, replay, motion, properties);
        actions.Controls.AddRange(new Control[] { outside, lines });
        outside.CheckedChanged += (_, _) => RefreshLabels();
        lines.CheckedChanged += (_, _) => RefreshLabels();
        chart.ViewChanged += (_, _) => RefreshZoom();
        var hint = new Label
        {
            Text = Gallery.Hint, Dock = DockStyle.Fill, AutoSize = true, UseMnemonic = false,
            Margin = new Padding(0, 10, 0, 0), ForeColor = Color.FromArgb(83, 105, 129)
        };
        layout.Controls.Add(header, 0, 0);
        layout.Controls.Add(actions, 0, 1);
        var options = LegendToolbar(legend, out var syncLegend);
        var menu = new ContextMenuStrip();
        chart.ContextMenuStrip = menu;
        chart.Disposed += (_, _) => menu.Dispose();
        menu.Items.Add("Thiết kế...", null, (_, _) =>
        {
            if (chart.ShowDesigner() == null)
            {
                return;
            }

            syncLegend();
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
        });
        layout.Controls.Add(options, 0, 2);
        var preview = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Margin = Padding.Empty, RowCount = 1, ColumnCount = 2
        };
        preview.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        preview.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 294));
        preview.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        preview.Controls.Add(chart, 0, 0);
        preview.Controls.Add(inspector, 1, 0);
        properties.CheckedChanged += (_, _) =>
        {
            inspector.Visible = properties.Checked;
            preview.ColumnStyles[1].Width = properties.Checked ? LogicalToDeviceUnits(294) : 0;
        };
        layout.Controls.Add(preview, 0, 3);
        layout.Controls.Add(hint, 0, 4);
        // Reserve enough height for wrapped rows even at the smallest window size.
        layout.Layout += (_, _) =>
        {
            if (!IsHandleCreated || layout.Width <= 0) return;
            var available = new Size(layout.Width, 0);
            var height = header.GetPreferredSize(available).Height + header.Margin.Vertical
                + actions.GetPreferredSize(available).Height + actions.Margin.Vertical
                + options.GetPreferredSize(available).Height + options.Margin.Vertical
                + chart.MinimumSize.Height + hint.GetPreferredSize(available).Height + hint.Margin.Vertical;
            var required = Height - ClientSize.Height + Padding.Vertical + height;
            var minimum = new Size(MinimumSize.Width, Math.Max(LogicalToDeviceUnits(400), required));
            if (MinimumSize != minimum) MinimumSize = minimum;
        };
        Controls.Add(layout);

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
            model.Theme = dark.Checked ? ChartTheme.Dark : ChartTheme.Light;
            BackColor = dark.Checked ? Color.FromArgb(11, 20, 35) : Color.FromArgb(241, 245, 250);
            ForeColor = dark.Checked ? Color.WhiteSmoke : Color.FromArgb(23, 45, 71);
            hint.ForeColor = dark.Checked ? Color.LightSteelBlue : Color.FromArgb(83, 105, 129);
            foreach (Control control in actions.Controls)
                if (control is Button button)
                    button.BackColor = dark.Checked ? Color.FromArgb(38, 55, 79) : Color.White;
            chart.Focus();
        };
        mode.SelectedIndexChanged += (_, _) =>
        {
            hint.Text = Gallery.GetHint(mode.SelectedIndex);
            Gallery.Update(model, mode.SelectedIndex, revision);
            inspector.Bind(model);
            RefreshLabels();
            chart.ReplayAnimation();
            RefreshZoom();
        };

        mode.SelectedIndex = Gallery.DefaultMode;
        Shown += (_, _) => { layout.PerformLayout(); chart.Focus(); };
        ResumeLayout(true);

        void UpdateData()
        {
            Gallery.UpdateData(model, mode.SelectedIndex, ++revision);
            RefreshLabels();
        }

        void RefreshLabels()
        {
            var pie = Gallery.SetPieLabels(model, outside.Checked, lines.Checked);
            outside.Visible = lines.Visible = pie;
            lines.Enabled = outside.Checked;
        }

        Button ActionButton(string text, Action action)
        {
            var button = new Button
            {
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Text = text, Padding = new Padding(8, 3, 8, 3),
                FlatStyle = FlatStyle.Flat, BackColor = Color.White
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(190, 204, 222);
            button.Click += (_, _) =>
            {
                action();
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
                if (child != show) child.Enabled = show.Checked;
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
            box.SelectedIndexChanged += (_, _) => { if (box.SelectedIndex >= 0) changed(box.SelectedIndex); };
            return box;
        }
    }

    private static FlowLayoutPanel Toolbar(params Control[] controls)
    {
        var row = new FlowLayoutPanel
        {
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill, WrapContents = true, Margin = new Padding(0, 0, 0, 8)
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
            if (!IsHandleCreated) return;
            var longest = 0;
            foreach (var item in Items)
                longest = Math.Max(longest, TextRenderer.MeasureText(GetItemText(item), Font).Width);
            Width = longest + SystemInformation.VerticalScrollBarWidth + Font.Height;
        }
    }
}
