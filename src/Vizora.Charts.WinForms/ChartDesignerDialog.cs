using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Vizora.Charts.WinForms;

public partial class ChartControl
{
    /// <summary>Edits the current model and returns the applied XML, or null on cancellation.</summary>
    public string? ShowDesigner()
    {
        using var dialog = new ChartDesignerDialog(this);
        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.Design.Result : null;
    }
}

internal sealed class ChartDesignerDialog : Form
{
    internal ChartDesign Design
    {
        get;
    }
    private readonly ChartControl preview;
    private readonly Panel settings = new() { AutoScroll = true };
    private readonly Panel navigation = new() { AutoScroll = true, BackColor = Color.FromArgb(248, 250, 253) };
    private readonly Panel paper = new();
    private readonly Panel body = new();
    private readonly Label heading = new();
    private readonly Label count = new();
    private readonly Label error = new();
    private readonly TextBox xml = new()
    {
        Name = "Xml",
        Multiline = true,
        WordWrap = false,
        ScrollBars = ScrollBars.Both,
        MaxLength = 0,
        Dock = DockStyle.Fill,
        Visible = false,
        AcceptsReturn = true,
        Font = new Font("Consolas", 10),
        BackColor = Color.FromArgb(247, 249, 253)
    };
    private readonly CheckBox data = new() { AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Button toggle = Command("XML...");
    private readonly Button copy;
    private ChartDesign.Page[] pages = Array.Empty<ChartDesign.Page>();
    private int active;
    private static Color Ink => Rgb(0x172d47);
    private static Color Accent => Rgb(0x2557c7);
    private static Color Muted => Rgb(0x546981);
    private static Color Line => Rgb(0xdfe6f0);
    private static Color Rgb(int value) => Color.FromArgb(value >> 16 & 255, value >> 8 & 255, value & 255);
    private int Px(int value) => LogicalToDeviceUnits(value);

    internal ChartDesignerDialog(ChartControl chart)
    {
        Design = new ChartDesign(chart.Model ?? throw new InvalidOperationException("No ChartModel assigned."));
        Text = Design.Text("Thiết kế biểu đồ");
        copy = Command(Design.Text("Sao chép"));
        data.Text = Design.Text("Kèm dữ liệu");
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9);
        ClientSize = new Size(1130, 646);
        MinimumSize = new Size(852, 486);
        BackColor = Color.White;
        ForeColor = Ink;
        preview = new ChartControl
        {
            AnimationEnabled = false,
            Font = chart.Font,
            Dock = DockStyle.Fill
        };

        var content = new Panel { Dock = DockStyle.Fill };
        body.Dock = DockStyle.Fill;
        content.Controls.Add(body);
        content.Controls.Add(xml);
        var apply = Command(Design.Text("Áp dụng"));
        apply.BackColor = Accent;
        apply.FlatAppearance.BorderColor = Accent;
        apply.FlatAppearance.MouseOverBackColor = Rgb(0x1846ac);
        apply.ForeColor = Color.White;
        var cancel = Command(Design.Text("Hủy"));
        cancel.DialogResult = DialogResult.Cancel;
        CancelButton = cancel;
        AcceptButton = apply;
        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Bottom,
            ColumnCount = 6,
            AutoSize = true,
            Padding = new Padding(15, 10, 15, 10),
            BackColor = Color.White
        };
        footer.Paint += (_, e) => e.Graphics.DrawLine(Pens.Gainsboro, 0, 0, footer.Width, 0);
        for (var i = 0; i < 6; i++)
        {
            footer.ColumnStyles.Add(i == 3
                ? new ColumnStyle(SizeType.Percent, 100)
                : new ColumnStyle(SizeType.AutoSize));
        }

        copy.Visible = false;
        copy.Click += (_, _) =>
        {
            xml.SelectAll();
            xml.Copy();
            xml.Focus();
        };
        data.Margin = new Padding(12, 0, 0, 0);
        footer.Controls.Add(toggle, 0, 0);
        footer.Controls.Add(copy, 1, 0);
        footer.Controls.Add(data, 2, 0);
        footer.Controls.Add(cancel, 4, 0);
        footer.Controls.Add(apply, 5, 0);
        Controls.Add(content);
        Controls.Add(footer);
        toggle.Click += (_, _) => Execute(false);
        apply.Click += (_, _) => Execute(true);
    }

    private static Button Command(string text)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(86, 34),
            Padding = new Padding(8, 2, 8, 2),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.White,
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderColor = Rgb(0xccd6e4);
        button.FlatAppearance.MouseOverBackColor = Rgb(0xeff4fd);
        return button;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Font = new Font("Segoe UI", Px(13), FontStyle.Regular, GraphicsUnit.Pixel);
        var area = Screen.FromControl(this).WorkingArea;
        Width = Math.Min(Width, area.Width);
        Height = Math.Min(Height, area.Height);
        var rail = new Panel { Dock = DockStyle.Left, Width = Px(184), BackColor = navigation.BackColor };
        var brand = new Label
        {
            Text = "Vizora.Charts",
            Font = new Font("Segoe UI", Px(16), FontStyle.Bold, GraphicsUnit.Pixel),
            Dock = DockStyle.Top,
            Height = Px(66),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(Px(49), 0, 0, 0)
        };
        brand.Paint += (_, args) =>
        {
            using var brush = new SolidBrush(Accent);
            args.Graphics.FillRectangle(brush, Px(13), Px(19), Px(28), Px(28));
            var heights = new[] { 8, 16, 12 };
            for (var i = 0; i < heights.Length; i++)
            {
                args.Graphics.FillRectangle(Brushes.White, Px(18 + i * 7), Px(41 - heights[i]), Px(4), Px(heights[i]));
            }
        };
        navigation.Dock = DockStyle.Fill;
        rail.Controls.Add(navigation);
        rail.Controls.Add(brand);

        var properties = new Panel
        {
            Dock = DockStyle.Left,
            Width = Px(288),
            Padding = new Padding(Px(17), 0, 0, 0)
        };
        properties.Paint += (_, args) => args.Graphics.DrawLine(Pens.Gainsboro, 0, 0, 0, properties.Height);
        heading.Dock = DockStyle.Top;
        heading.AutoEllipsis = true;
        heading.Height = Px(57);
        heading.Font = new Font("Segoe UI", Px(19), FontStyle.Bold, GraphicsUnit.Pixel);
        heading.TextAlign = ContentAlignment.MiddleLeft;
        error.Dock = DockStyle.Bottom;
        error.Height = Px(46);
        error.ForeColor = Rgb(0xb62a38);
        error.Text = Design.Text("Kiểm tra ô màu đỏ trước khi chuyển mục.");
        error.Visible = false;
        settings.Dock = DockStyle.Fill;
        properties.Controls.Add(settings);
        properties.Controls.Add(heading);
        properties.Controls.Add(error);

        var canvas = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Rgb(0xeff3f9),
            Padding = new Padding(Px(18), 0, Px(18), Px(18))
        };
        var status = new Panel { Dock = DockStyle.Top, Height = Px(57) };
        var caption = new Label
        {
            Dock = DockStyle.Fill,
            Text = Design.Text("Xem trước"),
            Font = new Font("Segoe UI", Px(15), FontStyle.Bold, GraphicsUnit.Pixel),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(Px(15), 0, 0, 0)
        };
        caption.Paint += (_, args) =>
        {
            using var brush = new SolidBrush(Rgb(0x009681));
            args.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            args.Graphics.FillEllipse(brush, 0, (caption.Height - Px(8)) / 2, Px(8), Px(8));
        };
        count.Dock = DockStyle.Right;
        count.ForeColor = Muted;
        count.TextAlign = ContentAlignment.MiddleRight;
        status.Controls.Add(caption);
        status.Controls.Add(count);
        paper.Dock = DockStyle.Fill;
        paper.Padding = new Padding(Px(8));
        paper.Controls.Add(preview);
        canvas.Controls.Add(paper);
        canvas.Controls.Add(status);
        body.Controls.Add(canvas);
        body.Controls.Add(properties);
        body.Controls.Add(rail);
        BuildFields();
    }

    private TableLayoutPanel Stack(Panel parent, int left, int right)
    {
        if (parent.Controls.Count > 0)
        {
            parent.Controls[0].Dispose();
        }

        parent.AutoScrollPosition = Point.Empty;
        var table = new TableLayoutPanel
        {
            ColumnCount = 1,
            AutoSize = true,
            Dock = DockStyle.Top,
            Padding = new Padding(Px(left), 0, Px(right), Px(12))
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return table;
    }

    private Label Caption(string text, int before = 14) => new()
    {
        Text = text.ToUpperInvariant(),
        ForeColor = Muted,
        AutoSize = true,
        Font = new Font("Segoe UI", Px(11), FontStyle.Bold, GraphicsUnit.Pixel),
        Margin = new Padding(2, Px(before), 0, Px(8))
    };

    private void BuildFields()
    {
        preview.Model = Design.Preview;
        data.Checked = Design.IncludeData;
        count.Text = Design.Summary;
        count.Width = TextRenderer.MeasureText(count.Text, Font).Width + Px(6);
        pages = Design.Sections().ToArray();
        active = Math.Min(active, pages.Length - 1);
        var table = Stack(navigation, 9, 9);
        table.Controls.Add(Caption(Design.Text("Thiết lập"), 2));
        var series = false;
        foreach (var page in pages)
        {
            if (!series && page.Index >= 0)
            {
                series = true;
                table.Controls.Add(Caption(Design.Text("Chuỗi dữ liệu"), 22));
            }

            var item = Command("");
            item.AutoSize = false;
            item.Dock = DockStyle.Top;
            item.Height = Px(page.Index < 0 ? 41 : 55);
            item.Margin = new Padding(0, 1, 0, 1);
            item.FlatAppearance.BorderSize = 0;
            item.Tag = page;
            item.Paint += (_, args) => DrawPage(item, page, args.Graphics);
            item.Click += (_, _) =>
            {
                if (Design.CanNavigate)
                {
                    active = Array.IndexOf(pages, page);
                    ShowPage();
                }
            };
            table.Controls.Add(item);
        }

        navigation.Controls.Add(table);
        ShowPage();
    }

    private void DrawPage(Button button, ChartDesign.Page page, Graphics g)
    {
        var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPrefix;
        var bounds = new Rectangle(Px(34), 0, button.Width - Px(38), button.Height);
        if (page.Index < 0)
        {
            using var icons = new Font("Segoe MDL2 Assets", Px(16), FontStyle.Regular, GraphicsUnit.Pixel);
            TextRenderer.DrawText(g, page.Icon, icons, new Rectangle(Px(6), 0, Px(26), button.Height),
                button.ForeColor, flags);
            TextRenderer.DrawText(g, Design.Text(page.Name), Font, bounds, button.ForeColor, flags);
            return;
        }

        using var swatch = new SolidBrush(Rgb(Design.SeriesColor(page.Index)));
        g.FillRectangle(swatch, Px(11), Px(13), Px(10), Px(10));
        bounds.Height = button.Height / 2;
        bounds.Y = Px(4);
        TextRenderer.DrawText(g, Design.SeriesName(page.Index), Font, bounds, button.ForeColor, flags);
        bounds.Y = bounds.Height - Px(3);
        using var small = new Font("Segoe UI", Px(11), FontStyle.Regular, GraphicsUnit.Pixel);
        TextRenderer.DrawText(g, Design.Text(page.Name), small, bounds, Muted, flags);
    }

    private void RefreshNavigation()
    {
        paper.BackColor = Rgb(Design.Preview.Theme.Background);
        foreach (var item in navigation.Controls[0].Controls.OfType<Button>())
        {
            var page = (ChartDesign.Page)item.Tag;
            item.AccessibleName = page.Index < 0 ? Design.Text(page.Name) : Design.SeriesName(page.Index);
            item.BackColor = page == pages[active] ? Rgb(0xe2ecff) : navigation.BackColor;
            item.ForeColor = page == pages[active] ? Accent : Ink;
            item.Invalidate();
        }
    }

    private void ShowPage()
    {
        RefreshNavigation();
        var page = pages[active];
        heading.Text = Design.Heading(page);
        var table = Stack(settings, 0, 16);
        foreach (var action in Design.GuideActions(page))
        {
            var button = Command(Design.Text(action.Text));
            button.Dock = DockStyle.Top;
            button.Click += (_, _) =>
            {
                if (Design.CanNavigate)
                {
                    active = action.Run();
                    BuildFields();
                }
            };
            table.Controls.Add(button);
        }
        foreach (var field in page.Fields)
        {
            if (page.Group(field.Key) is string group)
            {
                table.Controls.Add(Caption(Design.Text(group), table.Controls.Count == 0 ? 4 : 16));
            }

            if (field.Key == "Theme" && field.Choices!.Length == 2)
            {
                table.Controls.Add(ThemeButtons(field));
                continue;
            }

            var editor = CreateEditor(field);
            editor.Name = field.Key;
            editor.AccessibleName = Design.Text(field.Label);
            editor.Dock = DockStyle.Top;
            editor.Margin = new Padding(2, 0, 2, Px(8));
            if (editor is not CheckBox)
            {
                table.Controls.Add(new Label
                {
                    Text = Design.Text(field.Label),
                    AutoSize = true,
                    Margin = new Padding(1, Px(3), 0, Px(5))
                });
            }

            if (editor is not TextBox input)
            {
                table.Controls.Add(editor);
            }
            else
            {
                var frame = new Panel
                {
                    BackColor = Color.White,
                    Padding = new Padding(Px(7), Px(6), Px(7), Px(6)),
                    Dock = DockStyle.Top,
                    Height = Font.Height + Px(16),
                    Margin = new Padding(2, 0, 2, Px(7))
                };
                frame.Paint += (_, args) => ControlPaint.DrawBorder(args.Graphics, frame.ClientRectangle,
                    input.Focused ? Accent : Rgb(0xccd6e4), ButtonBorderStyle.Solid);
                input.GotFocus += (_, _) => frame.Invalidate();
                input.LostFocus += (_, _) => frame.Invalidate();
                input.BackColorChanged += (_, _) => frame.BackColor = input.BackColor;
                frame.Controls.Add(input);
                table.Controls.Add(frame);
                if (field.Key.EndsWith("Color", StringComparison.Ordinal))
                {
                    var chips = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top };
                    foreach (var rgb in ChartPalette.All.SelectMany(p => p.Colors.Take(3)))
                    {
                        var chip = new Button
                        {
                            Width = Px(20),
                            Height = Px(20),
                            BackColor = Rgb(rgb),
                            FlatStyle = FlatStyle.Flat,
                            Margin = new Padding(0, 0, Px(5), Px(4)),
                            Cursor = Cursors.Hand,
                            AccessibleName = DesignField.Hex(rgb)
                        };
                        chip.FlatAppearance.BorderSize = 0;
                        chip.Click += (_, _) => input.Text = DesignField.Hex(rgb);
                        chips.Controls.Add(chip);
                    }

                    table.Controls.Add(chips);
                }
            }
        }

        if (active == 0 && Design.Preview.Series.Count > 0)
        {
            table.Controls.Add(Caption(Design.Text("Bảng màu chuỗi")));
            foreach (var palette in ChartPalette.All)
            {
                var pick = Command(Design.Preview.Localization[palette.NameKey]);
                pick.Dock = DockStyle.Top;
                pick.TextAlign = ContentAlignment.MiddleLeft;
                pick.AutoSize = false;
                pick.Height = Px(40);
                pick.Margin = new Padding(2, 0, 2, Px(7));
                pick.Paint += (_, args) =>
                {
                    for (var i = 0; i < palette.Colors.Count; i++)
                    {
                        using var brush = new SolidBrush(Rgb(palette.Colors[i]));
                        var x = pick.Width - Px(9 + (palette.Colors.Count - i) * 17);
                        args.Graphics.FillRectangle(brush, x, (pick.Height - Px(18)) / 2, Px(15), Px(18));
                    }
                };
                pick.Click += (_, _) =>
                {
                    palette.ApplyTo(Design.Preview);
                    RefreshNavigation();
                };
                table.Controls.Add(pick);
            }
        }

        settings.Controls.Add(table);
    }

    private TableLayoutPanel ThemeButtons(DesignField field)
    {
        var themes = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, Dock = DockStyle.Top, Margin = Padding.Empty };
        foreach (var choice in field.Choices!)
        {
            themes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var dark = choice == "Tối";
            var button = Command(Design.Text(choice));
            button.AutoSize = false;
            button.Height = Px(53);
            button.Dock = DockStyle.Top;
            button.BackColor = dark ? Ink : Rgb(0xf7faff);
            button.ForeColor = dark ? Color.White : Ink;
            button.FlatAppearance.BorderSize = Px(2);
            button.FlatAppearance.BorderColor = field.Value == choice ? Accent : Line;
            button.FlatAppearance.MouseOverBackColor = dark ? Rgb(0x273c56) : Rgb(0xeff4fd);
            button.Click += (_, _) =>
            {
                Design.Edit(field, choice);
                RefreshNavigation();
                foreach (var other in themes.Controls.OfType<Button>())
                {
                    other.FlatAppearance.BorderColor = other == button ? Accent : Line;
                }
            };
            themes.Controls.Add(button);
        }

        return themes;
    }

    private Control CreateEditor(DesignField field)
    {
        if (field.Choices is string[] choices)
        {
            if (choices.SequenceEqual(new[] { "true", "false" }))
            {
                var check = new CheckBox { Text = Design.Text(field.Label), Checked = field.Value == "true", AutoSize = true };
                check.CheckedChanged += (_, _) => Design.Edit(field, check.Checked ? "true" : "false");
                return check;
            }

            var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            combo.Items.AddRange(field.Captions!.Select(Design.Text).ToArray());
            combo.SelectedIndex = Array.IndexOf(choices, field.Value);
            combo.SelectedIndexChanged += (_, _) =>
            {
                if (combo.SelectedIndex >= 0)
                {
                    Design.Edit(field, choices[combo.SelectedIndex]);
                    RefreshNavigation();
                }
            };
            return combo;
        }

        var input = new TextBox { Text = field.Value, BorderStyle = BorderStyle.None, ForeColor = Ink };
        input.TextChanged += (_, _) =>
        {
            input.BackColor = Design.Edit(field, input.Text) ? Color.White : Color.MistyRose;
            error.Visible = !Design.CanNavigate;
            if (field.Key == "Name" || field.Key.Contains("Color"))
            {
                RefreshNavigation();
            }
        };
        return input;
    }

    private void Execute(bool apply)
    {
        try
        {
            if (xml.Visible)
            {
                Design.Import(xml.Text);
                if (!apply)
                {
                    BuildFields();
                }
            }
            else
            {
                Design.IncludeData = data.Checked;
                if (!apply)
                {
                    xml.Text = Design.Export();
                    xml.SelectAll();
                }
            }

            if (apply)
            {
                Design.Apply();
                DialogResult = DialogResult.OK;
                return;
            }

            xml.Visible = !xml.Visible;
            copy.Visible = xml.Visible;
            body.Visible = data.Visible = !xml.Visible;
            toggle.Text = xml.Visible ? Design.Text("Xem trước") : "XML...";
            if (xml.Visible)
            {
                xml.Focus();
            }
        }
        catch (Exception e) when (ChartDesign.IsInputError(e))
        {
            MessageBox.Show(this, e.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
