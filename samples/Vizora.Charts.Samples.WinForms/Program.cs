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
        Text = "Vizora.Charts  /  WinForms";
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(980, 580);
        MinimumSize = new Size(700, 400);
        BackColor = Color.FromArgb(241, 245, 250);
        ForeColor = Color.FromArgb(23, 45, 71);
        Font = new Font("Segoe UI", 10);
        Padding = new Padding(22, 18, 22, 12);
        var model = new ChartModel();
        var chart = new ChartControl { Model = model, Dock = DockStyle.Fill };
        var header = new Panel { Dock = DockStyle.Top, Height = 92 };
        var brand = new Label { Text = "Vizora.Charts", Font = new Font("Segoe UI", 13, FontStyle.Bold),
            AutoSize = true, Location = new Point(0, 3) };
        var mode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 218, DropDownWidth = 265, Location = new Point(136, 5) };
        mode.Items.AddRange(Gallery.Modes);
        var update = new Button { Text = "Đổi dữ liệu", Width = 106, Height = 34, Location = new Point(365, 1),
            FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(46, 87, 195), ForeColor = Color.White };
        update.FlatAppearance.BorderSize = 0;
        header.Controls.AddRange(new Control[] { brand, mode, update });
        var dark = new CheckBox { Text = "Tối", AutoSize = true, Location = new Point(485, 6) };
        var animation = new CheckBox { Text = "Rê chuột", AutoSize = true, Checked = true, Location = new Point(545, 6) };
        animation.CheckedChanged += (_, _) => chart.HoverAnimationEnabled = animation.Checked;
        header.Controls.Add(animation);
        var zoom = new Label { Location = new Point(46, 48), Width = 72, Height = 30, TextAlign = ContentAlignment.MiddleCenter };
        var minus = ActionButton("−", 0, 44, () => chart.Zoom(.8));
        var plus = ActionButton("+", 120, 44, () => chart.Zoom(1.25));
        var reset = ActionButton("Đặt lại", 176, 85, () => chart.ResetView());
        ActionButton("Bỏ chọn", 271, 88, chart.ClearSelection);
        var replay = ActionButton("Phát lại", 375, 96, chart.ReplayAnimation);
        var motion = new CheckBox { Text = "Chuyển động", AutoSize = true, Checked = true, Location = new Point(485, 53) };
        motion.CheckedChanged += (_, _) => chart.AnimationEnabled = replay.Enabled = motion.Checked;
        header.Controls.AddRange(new Control[] { dark, zoom, motion });
        chart.ViewChanged += (_, _) => RefreshZoom();
        var hint = new Label { Text = Gallery.Hint, Dock = DockStyle.Bottom, Height = 40,
            TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(83, 105, 129) };
        Controls.Add(chart);
        Controls.Add(header);
        Controls.Add(hint);
        int revision = 0;
        chart.SelectionChanged += (_, _) => hint.Text = chart.SelectedPoint?.Tooltip ?? chart.SelectedSlice?.Tooltip ?? Gallery.GetHint(mode.SelectedIndex);
        dark.CheckedChanged += (_, _) =>
        {
            model.Theme = dark.Checked ? ChartTheme.Dark : ChartTheme.Light;
            BackColor = dark.Checked ? Color.FromArgb(11, 20, 35) : Color.FromArgb(241, 245, 250);
            ForeColor = dark.Checked ? Color.WhiteSmoke : Color.FromArgb(23, 45, 71);
            hint.ForeColor = dark.Checked ? Color.LightSteelBlue : Color.FromArgb(83, 105, 129);
            foreach (Control control in header.Controls)
                if (control is Button button && button != update)
                    button.BackColor = dark.Checked ? Color.FromArgb(38, 55, 79) : Color.White;
            chart.Focus();
        };
        mode.SelectedIndexChanged += (_, _) =>
        {
            hint.Text = Gallery.GetHint(mode.SelectedIndex);
            Gallery.Update(model, mode.SelectedIndex, revision);
            chart.ReplayAnimation();
            RefreshZoom();
        };
        update.Click += (_, _) => Gallery.Update(model, mode.SelectedIndex, ++revision);
        mode.SelectedIndex = Gallery.DefaultMode;
        Shown += (_, _) => chart.Focus();
        return;

        Button ActionButton(string text, int x, int width, Action action)
        {
            var button = new Button { Text = text, Location = new Point(x, 48), Width = width,
                Height = 30, FlatStyle = FlatStyle.Flat, BackColor = Color.White };
            button.FlatAppearance.BorderColor = Color.FromArgb(190, 204, 222);
            button.Click += (_, _) => { action(); chart.Focus(); };
            header.Controls.Add(button);
            return button;
        }

        void RefreshZoom()
        {
            bool axes = mode.SelectedIndex < Gallery.FirstCircularMode || mode.SelectedIndex >= Gallery.FirstInteractiveMode;
            zoom.Text = axes ? $"{chart.ZoomFactor * 100:0}%" : "—";
            minus.Enabled = reset.Enabled = axes && chart.ZoomFactor > 1;
            plus.Enabled = axes && chart.ZoomFactor < 32;
        }
    }
}
