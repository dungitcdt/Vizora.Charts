using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Vizora.Charts.Samples;

// Both desktop demos use the same catalog, keyboard navigation and search.
public sealed class SampleNavigator : UserControl
{
    private sealed class Group
    {
        public readonly string Title;
        public readonly int Icon;
        public readonly int[] Modes;
        public Group(string title, int icon, params int[] modes)
        {
            Title = title;
            Icon = icon;
            Modes = modes;
        }
    }

    private static readonly Group[] Charts =
    {
        new("Kết hợp", 0, 2, 16, 6, 7, 59),
        new("Cột · Column", 1, 1, 52, 3, 9, 10, 17, 40, 49, 58),
        new("Đường · Line", 2, 0, 35, 36, 4, 5),
        new("Thanh · Bar", 3, 8, 11, 12, 41, 48, 60),
        new("Vùng · Area", 4, 13, 37, 38, 39, 57),
        new("Tròn · Pie", 5, 19, 20, 44, 22),
        new("Vòng · Doughnut", 6, 18, 21, 45),
        new("Điểm & bong bóng", 7, 14, 15),
        new("Radar & Gauge", 8, 25, 47, 27),
        new("Tài chính", 9, 26, 46, 33),
        new("Phễu & kim tự tháp", 10, 34, 42, 43),
        new("Bản đồ & phân cấp", 11, 29, 30, 31, 32),
        new("Luồng · Sankey", 12, 28)
    };

    private static readonly Group[] Features =
    {
        new("Nguồn dữ liệu", 11, 50, 51),
        new("Hiển thị & xuất file", 1, 53, 55, 61),
        new("Tương tác", 2, 54, 23, 56, 62, 63),
        new("Hiệu năng", 0, 24)
    };

    private static readonly Color Navy = Color.FromArgb(19, 32, 55);
    private static readonly Color Soft = Color.FromArgb(162, 183, 213);
    private static readonly Color Accent = Color.FromArgb(94, 221, 198);
    private static readonly Color Slate = Color.FromArgb(34, 51, 79);
    private readonly TreeView tree = new SmoothTree();
    private readonly TextBox search = new();
    private readonly Label count = new();
    private readonly Button[] tabs = new Button[2];
    private readonly Label placeholder = new();
    private readonly Button clear = new();
    private readonly Dictionary<int, TreeNode> nodes = new();
    private readonly HashSet<Group> opened = new() { Charts[0], Features[0], Features[1], Features[2], Features[3] };
    private int activeTab;
    private int selected = -1;
    private bool filling;
    private readonly Font heading = new("Segoe UI Semibold", 10);
    private readonly Font logo = new("Segoe UI Semibold", 15);
    private readonly Font small = new("Segoe UI", 8.5f);

    private sealed class SmoothTree : TreeView
    {
        public SmoothTree()
        {
            DoubleBuffered = true;
        }
    }

    public event EventHandler? SampleChanged;

    public int SelectedIndex
    {
        get => selected;
        set
        {
            var group = AllGroups.Single(g => g.Modes.Contains(value));
            if (!nodes.ContainsKey(value))
            {
                activeTab = Features.Contains(group) ? 1 : 0;
                if (search.TextLength == 0)
                {
                    Populate();
                }
                else
                {
                    search.Clear();
                }
            }
            Choose(value);
        }
    }

    public string GroupTitle => selected < 0 ? "" : AllGroups.Single(g => g.Modes.Contains(selected)).Title;
    public string SectionTitle => Features.Any(g => g.Modes.Contains(selected)) ? "Tính năng" : "Biểu đồ";
    public static IEnumerable<int> Catalog => AllGroups.SelectMany(g => g.Modes);
    private static IEnumerable<Group> AllGroups => Charts.Concat(Features);
    private int Px(int value) => (int)Math.Round(value * Font.Height / 17.0);

    public SampleNavigator(string platform)
    {
        Name = "Samples";
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Navy;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 9.5f);
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Margin = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var height in new[] { 74, 49, 49, 0, 39 })
        {
            layout.RowStyles.Add(height == 0 ? new RowStyle(SizeType.Percent, 100) :
                new RowStyle(SizeType.Absolute, Px(height)));
        }

        var brand = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        brand.Paint += (_, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using var brush = new SolidBrush(Accent);
            for (var i = 0; i < 3; i++)
            {
                var height = Px(12 + i * 8);
                g.FillRectangle(brush, Px(20 + i * 9), brand.Height / 2 + Px(13) - height, Px(6), height);
            }
            TextRenderer.DrawText(g, "Vizora.Charts", logo, new Rectangle(Px(52), 0, brand.Width, brand.Height),
                Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        };
        layout.Controls.Add(brand, 0, 0);
        var field = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Slate,
            Margin = new Padding(Px(14), 0, Px(14), Px(10))
        };
        search.Name = "SearchSamples";
        search.AccessibleName = "Tìm mẫu biểu đồ";
        search.BorderStyle = BorderStyle.None;
        search.BackColor = Slate;
        search.ForeColor = Color.White;
        placeholder.AutoSize = true;
        placeholder.Text = "Tìm mẫu...    Ctrl+F";
        placeholder.ForeColor = Soft;
        placeholder.Click += (_, _) => search.Focus();
        clear.FlatStyle = FlatStyle.Flat;
        clear.FlatAppearance.BorderSize = 0;
        clear.AccessibleName = "Xóa tìm kiếm";
        clear.Text = "×";
        clear.Font = heading;
        clear.Dock = DockStyle.Right;
        clear.Width = Px(30);
        clear.Click += (_, _) =>
        {
            search.Clear();
            search.Focus();
        };
        field.Controls.AddRange(new Control[] { placeholder, search, clear });
        field.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(Soft, Px(2));
            var y = field.Height / 2;
            e.Graphics.DrawEllipse(pen, Px(12), y - Px(7), Px(10), Px(10));
            e.Graphics.DrawLine(pen, Px(21), y + Px(2), Px(26), y + Px(7));
        };
        field.Layout += (_, _) =>
        {
            search.SetBounds(Px(34), (field.Height - search.Height) / 2, Math.Max(10, field.Width - Px(67)), search.Height);
            placeholder.Location = new Point(search.Left - 2, search.Top);
        };
        layout.Controls.Add(field, 0, 1);
        var bar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(Px(14), 0, Px(14), Px(8))
        };
        for (var i = 0; i < 2; i++)
        {
            var tab = i;
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var button = tabs[i] = new Button
            {
                Text = i == 0 ? "Biểu đồ" : "Tính năng",
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                Margin = Padding.Empty,
                Font = heading,
                Name = "CatalogTab" + i
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Slate;
            button.Click += (_, _) =>
            {
                activeTab = tab;
                search.Clear();
                Populate();
            };
            button.Paint += (_, e) =>
            {
                using var brush = new SolidBrush(activeTab == tab ? Accent : Slate);
                e.Graphics.FillRectangle(brush, 0, button.Height - Px(3), button.Width, Px(3));
            };
            bar.Controls.Add(button, i, 0);
        }
        layout.Controls.Add(bar, 0, 2);
        tree.Name = "SampleTree";
        tree.AccessibleName = "Danh mục mẫu";
        tree.Dock = DockStyle.Fill;
        tree.HideSelection = false;
        tree.BackColor = Navy;
        tree.ForeColor = Color.White;
        tree.BorderStyle = BorderStyle.None;
        tree.ShowLines = tree.ShowPlusMinus = tree.ShowRootLines = false;
        tree.FullRowSelect = true;
        tree.Scrollable = true;
        tree.ShowNodeToolTips = true;
        tree.Indent = Px(17);
        tree.ItemHeight = Px(36);
        tree.Margin = new Padding(Px(8), 0, Px(4), 0);
        tree.DrawMode = TreeViewDrawMode.OwnerDrawAll;
        tree.DrawNode += PaintRow;
        tree.NodeMouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left && e.Node.Tag is Group && e.Clicks == 1)
            {
                e.Node.Toggle();
            }
        };
        tree.AfterExpand += (_, e) =>
        {
            if (!filling && search.TextLength == 0 && e.Node.Tag is Group group)
            {
                opened.Add(group);
            }
            tree.Invalidate();
        };
        tree.AfterCollapse += (_, e) =>
        {
            if (!filling && search.TextLength == 0 && e.Node.Tag is Group group)
            {
                opened.Remove(group);
            }
            tree.Invalidate();
        };
        tree.AfterSelect += (_, e) =>
        {
            if (!filling && e.Node.Tag is int index)
            {
                Choose(index);
            }
        };
        tree.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && tree.SelectedNode?.Tag is Group)
            {
                tree.SelectedNode.Toggle();
                e.SuppressKeyPress = true;
            }
        };
        layout.Controls.Add(tree, 0, 3);
        count.Dock = DockStyle.Fill;
        count.ForeColor = Soft;
        count.TextAlign = ContentAlignment.MiddleLeft;
        count.Font = small;
        count.Margin = new Padding(Px(18), 0, 0, 0);
        layout.Controls.Add(count, 0, 4);
        Controls.Add(layout);

        void Placeholder() => placeholder.Visible = search.TextLength == 0 && !search.Focused;
        search.Enter += (_, _) => Placeholder();
        search.Leave += (_, _) => Placeholder();
        search.TextChanged += (_, _) =>
        {
            Placeholder();
            Populate();
        };
        search.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                search.Clear();
                tree.Focus();
                e.SuppressKeyPress = true;
            }
            else if ((e.KeyCode == Keys.Enter || e.KeyCode == Keys.Down) && nodes.Count > 0)
            {
                tree.Focus();
                Choose((int)tree.Nodes[0].Nodes[0].Tag);
                e.SuppressKeyPress = true;
            }
        };
        count.Tag = platform;
        Populate();
    }

    public void RevealSelection()
    {
        if (tree.SelectedNode?.Parent is TreeNode parent)
        {
            tree.TopNode = parent;
            tree.SelectedNode.EnsureVisible();
        }
    }

    public void FindSample()
    {
        search.Focus();
        search.SelectAll();
    }

    private void Choose(int index)
    {
        var node = nodes[index];
        if (search.TextLength > 0 && node.Parent.Tag is Group group)
        {
            activeTab = Features.Contains(group) ? 1 : 0;
            opened.Add(group);
            UpdateTabs();
        }
        if (tree.SelectedNode != node)
        {
            tree.SelectedNode = node;
        }
        node.Parent.Expand();
        node.EnsureVisible();
        if (selected != index)
        {
            selected = index;
            SampleChanged?.Invoke(this, EventArgs.Empty);
            tree.Invalidate();
        }
    }

    private static string Fold(string value)
    {
        var normalized = value.ToLowerInvariant().Replace('đ', 'd').Normalize(NormalizationForm.FormD);
        return new string(normalized.Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray());
    }

    private void UpdateTabs()
    {
        tabs[0].ForeColor = activeTab == 0 ? Accent : Soft;
        tabs[1].ForeColor = activeTab == 1 ? Accent : Soft;
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.F))
        {
            FindSample();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void Populate()
    {
        var query = Fold(search.Text.Trim());
        filling = true;
        tree.BeginUpdate();
        try
        {
            nodes.Clear();
            tree.Nodes.Clear();
            clear.Visible = search.TextLength != 0;
            UpdateTabs();
            var groups = query.Length > 0 ? AllGroups : activeTab == 0 ? Charts : Features;
            foreach (var group in groups)
            {
                var parent = new TreeNode(group.Title) { Tag = group };
                foreach (var mode in group.Modes)
                {
                    var text = Gallery.Modes[mode];
                    if (query.Length > 0 && !Fold(group.Title + " " + text).Contains(query))
                    {
                        continue;
                    }
                    var node = new TreeNode(text) { Tag = mode, ToolTipText = text };
                    parent.Nodes.Add(node);
                    nodes.Add(mode, node);
                }
                if (parent.Nodes.Count > 0)
                {
                    tree.Nodes.Add(parent);
                    if (query.Length > 0 || opened.Contains(group))
                    {
                        parent.Expand();
                    }
                }
            }
            if (nodes.TryGetValue(selected, out var current) && current.Parent.IsExpanded)
            {
                tree.SelectedNode = current;
                current.EnsureVisible();
            }
            if (nodes.Count == 0)
            {
                tree.Nodes.Add("Không tìm thấy mẫu");
            }
            count.Text = $"{count.Tag}    /    {nodes.Count} mẫu" + (query.Length > 0 ? " tìm thấy" : "");
        }
        finally
        {
            tree.EndUpdate();
            filling = false;
        }
    }

    private void PaintRow(object sender, DrawTreeNodeEventArgs e)
    {
        var node = e.Node;
        var group = node.Tag as Group;
        var selectedLeaf = node.Tag is int id && id == selected;
        var rect = new Rectangle(0, e.Bounds.Top, tree.ClientSize.Width, e.Bounds.Height);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var ink = selectedLeaf ? Color.White : group != null ? Color.FromArgb(226, 234, 249) : Soft;
        var mid = rect.Top + rect.Height / 2;
        using var pen = new Pen(Soft, Px(2));
        using var bg = new SolidBrush(selectedLeaf ? Color.FromArgb(47, 93, 207) : Navy);
        g.FillRectangle(bg, rect);
        var left = Px(40);
        var right = Px(9);
        if (group != null)
        {
            DrawSymbol(g, group.Icon, Px(12), mid - Px(9), Px(18));
            right = Px(51);
            var x = rect.Right - Px(15);
            var d = Px(4);
            g.DrawLines(pen, node.IsExpanded
                ? new[] { new Point(x - d, mid - d / 2), new Point(x, mid + d / 2), new Point(x + d, mid - d / 2) }
                : new[] { new Point(x - d / 2, mid - d), new Point(x + d / 2, mid), new Point(x - d / 2, mid + d) });
            TextRenderer.DrawText(g, node.Nodes.Count.ToString(), small,
                new Rectangle(rect.Right - Px(52), rect.Y, Px(25), rect.Height), Soft,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        else if (node.Tag is int)
        {
            using var dot = new SolidBrush(selectedLeaf ? Color.White : Color.FromArgb(83, 110, 149));
            g.FillEllipse(dot, Px(21), mid - Px(2), Px(5), Px(5));
        }
        TextRenderer.DrawText(g, node.Text, group != null ? heading : Font,
            new Rectangle(left, rect.Top, Math.Max(0, rect.Width - left - right), rect.Height), ink,
            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        if (tree.Focused && node == tree.SelectedNode)
        {
            ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(rect, -1, -1), ink, Navy);
        }
    }

    private static void DrawSymbol(Graphics g, int icon, int x, int y, int width)
    {
        var state = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(width / 20f, width / 20f);
        using var pen = new Pen(icon % 2 == 0 ? Accent : Color.FromArgb(138, 179, 255), 1.8f)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        if (icon == 0 || icon == 1)
        {
            g.DrawLine(pen, 3, 18, 3, 12);
            g.DrawLine(pen, 9, 18, 9, 7);
            g.DrawLine(pen, 15, 18, 15, 10);
            if (icon == 0)
            {
                g.DrawLines(pen, new[] { new Point(1, 8), new Point(8, 2), new Point(14, 5), new Point(19, 1) });
            }
        }
        else if (icon == 2 || icon == 4)
        {
            g.DrawLines(pen, new[] { new Point(1, 14), new Point(7, 6), new Point(12, 11), new Point(18, 3) });
            if (icon == 4)
            {
                g.DrawLine(pen, 1, 17, 18, 17);
                g.DrawLine(pen, 18, 17, 18, 3);
            }
        }
        else if (icon == 3 || icon == 10)
        {
            for (var i = 0; i < 3; i++)
            {
                g.DrawLine(pen, 2 + (icon == 3 ? 0 : 3 * i), 4 + i * 6, 18 - 3 * i, 4 + i * 6);
            }
        }
        else if (icon == 5 || icon == 6)
        {
            g.DrawEllipse(pen, 2, 2, 16, 16);
            if (icon == 5)
            {
                g.DrawLine(pen, 10, 2, 10, 10);
                g.DrawLine(pen, 10, 10, 18, 10);
            }
            else
            {
                g.DrawEllipse(pen, 7, 7, 6, 6);
            }
        }
        else if (icon == 7)
        {
            g.DrawEllipse(pen, 2, 11, 6, 6);
            g.DrawEllipse(pen, 9, 2, 9, 9);
            g.DrawEllipse(pen, 14, 15, 3, 3);
        }
        else if (icon == 8)
        {
            g.DrawArc(pen, 2, 4, 16, 16, 155, 230);
            g.DrawLine(pen, 10, 13, 14, 8);
        }
        else if (icon == 9)
        {
            g.DrawLine(pen, 5, 5, 5, 19);
            g.DrawLine(pen, 14, 1, 14, 15);
            g.DrawRectangle(pen, 2, 8, 6, 7);
            g.DrawRectangle(pen, 11, 4, 6, 7);
        }
        else if (icon == 11)
        {
            g.DrawRectangle(pen, 2, 3, 16, 14);
            g.DrawLine(pen, 9, 3, 9, 17);
            g.DrawLine(pen, 9, 10, 18, 10);
        }
        else
        {
            g.DrawBezier(pen, 2, 3, 11, 3, 9, 13, 18, 13);
            g.DrawBezier(pen, 2, 8, 11, 8, 9, 18, 18, 18);
        }
        g.Restore(state);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            heading.Dispose();
            logo.Dispose();
            small.Dispose();
        }
    }
}
