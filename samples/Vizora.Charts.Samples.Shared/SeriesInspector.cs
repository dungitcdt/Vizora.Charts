using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Vizora.Charts.Samples;

public sealed class SeriesInspector : UserControl
{
    private readonly Button editData = new()
    {
        Name = "EditData",
        Text = "Sửa dữ liệu...",
        Dock = DockStyle.Top,
        AutoSize = true,
        Visible = false
    };
    private System.Data.DataTable? table;
    private bool editing;
    private readonly DataGridView rows = new()
    {
        Name = "SourceRows",
        Dock = DockStyle.Fill,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
        RowHeadersWidth = 32,
        BackgroundColor = Color.White,
        Visible = false
    };

    private readonly ComboBox selector = new()
    {
        Name = "SeriesSelector",
        DropDownStyle = ComboBoxStyle.DropDownList,
        Dock = DockStyle.Top,
        AccessibleName = "Chuỗi dữ liệu"
    };

    private readonly PropertyGrid grid = new()
    {
        Name = "SeriesProperties",
        Dock = DockStyle.Fill,
        ToolbarVisible = false,
        PropertySort = PropertySort.Categorized,
        HelpVisible = true,
        AccessibleName = "Thuộc tính chuỗi"
    };

    private SeriesBase[] series = Array.Empty<SeriesBase>();

    public void SetDark(bool dark)
    {
        BackColor = dark ? Color.FromArgb(20, 32, 51) : Color.White;
        ForeColor = dark ? Color.WhiteSmoke : Color.FromArgb(23, 45, 71);
        var surface = dark ? Color.FromArgb(34, 51, 79) : Color.FromArgb(241, 245, 250);
        grid.ViewBackColor = grid.HelpBackColor = grid.CategorySplitterColor = BackColor;
        grid.ViewForeColor = grid.HelpForeColor = grid.CategoryForeColor = ForeColor;
        grid.LineColor = grid.ViewBorderColor = grid.HelpBorderColor = surface;
        selector.BackColor = rows.BackgroundColor = rows.DefaultCellStyle.BackColor = BackColor;
        selector.ForeColor = rows.DefaultCellStyle.ForeColor = ForeColor;
        editData.BackColor = surface;
        editData.ForeColor = ForeColor;
    }

    public SeriesInspector()
    {
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.White;
        ForeColor = Color.FromArgb(23, 45, 71);
        Font = new Font("Segoe UI", 9);
        Padding = new Padding(6);
        var title = new Label
        {
            Text = "Thuộc tính",
            Dock = DockStyle.Top,
            AutoSize = true,
            Padding = new Padding(0, 2, 0, 6)
        };
        Controls.Add(rows);
        Controls.Add(grid);
        rows.DataError += (_, e) =>
        {
            e.ThrowException = false;
            if (e.RowIndex >= 0 && e.RowIndex < rows.Rows.Count)
            {
                rows.Rows[e.RowIndex].ErrorText = "Nhập tháng và số hợp lệ.";
            }
        };
        rows.RowValidating += (_, e) =>
        {
            if (table == null || e.RowIndex < 0 || e.RowIndex >= rows.Rows.Count)
            {
                return;
            }
            var row = rows.Rows[e.RowIndex];
            if (row.IsNewRow)
            {
                return;
            }
            var key = Convert.ToString(row.Cells[0].Value)?.Trim();
            if (series.Any(s => s.PivotMember.Length > 0) || table.Columns.Contains("Region"))
            {
                e.Cancel = string.IsNullOrWhiteSpace(key) ||
                    (table.Columns.Contains("Region") && string.IsNullOrWhiteSpace(Convert.ToString(row.Cells["Region"].Value)));
                row.ErrorText = e.Cancel ? "Nhập tháng và khu vực. Nhấn Esc để hủy." : "";
                return;
            }
            e.Cancel = string.IsNullOrWhiteSpace(key) || table.DefaultView.Cast<System.Data.DataRowView>()
                .Any(other => other != row.DataBoundItem && Convert.ToString(other[0]) == key);
            row.ErrorText = e.Cancel ? "Nhập tháng riêng biệt. Nhấn Esc để hủy." : "";
        };
        Controls.Add(selector);
        Controls.Add(editData);
        editData.Click += (_, _) => EditTable();
        Controls.Add(title);
        selector.SelectedIndexChanged += (_, _) => SelectSeries();
        grid.PropertyValueChanged += (_, e) =>
        {
            if (e.ChangedItem.PropertyDescriptor?.Name == nameof(SeriesBase.Name))
            {
                RefreshNames();
            }
        };
    }

    public void Bind(ChartModel model, bool retainSelection = false)
    {
        SetEditing(false);
        rows.DataSource = null;
        table = model.DataSource as System.Data.DataTable;
        rows.DataSource = table;
        editData.Visible = table != null;
        var previous = selector.SelectedIndex;
        grid.SelectedObject = null;
        series = model.Series.ToArray();
        selector.Items.Clear();
        if (series.Length > 1)
        {
            selector.Items.Add("Tất cả chuỗi");
        }
        foreach (var item in series)
        {
            selector.Items.Add(Caption(item));
        }
        if (series.Length > 0)
        {
            selector.SelectedIndex = retainSelection && previous >= 0 && previous < selector.Items.Count
                ? previous
                : series.Length > 1 && !series.All(s => s is LineSeries or RadarSeries) ? 1 : 0;
        }
    }

    private static string Caption(SeriesBase item)
    {
        var type = item.GetType().Name;
        return string.IsNullOrWhiteSpace(item.Name) ? type : $"{item.Name} · {type}";
    }

    private void RefreshNames()
    {
        for (var i = 0; i < series.Length; i++)
        {
            selector.Items[i + (series.Length > 1 ? 1 : 0)] = Caption(series[i]);
        }
    }

    private void SelectSeries()
    {
        var index = selector.SelectedIndex;
        if (index < 0)
        {
            return;
        }
        var selected = series.Length > 1 && index == 0
            ? series : new[] { series[series.Length == 1 ? 0 : index - 1] };
        grid.SelectedObjects = selected.Select(item => (object)new EditableSeries(item, table != null)).ToArray();
    }

    private void EditTable()
    {
        if (table == null || !rows.EndEdit())
        {
            return;
        }
        SetEditing(!editing);
    }

    private void SetEditing(bool value)
    {
        editing = value;
        rows.Visible = editing;
        grid.Visible = selector.Visible = !editing;
        editData.Text = editing ? "Quay lại thuộc tính" : "Sửa dữ liệu...";
    }

    // Exclude source collections and calculated layout flags from the live editor.
    private sealed class EditableSeries : CustomTypeDescriptor
    {
        private readonly SeriesBase item;

        private readonly bool bound;

        public EditableSeries(SeriesBase item, bool bound)
        {
            this.item = item;
            this.bound = bound;
        }

        public override object GetPropertyOwner(PropertyDescriptor pd) => item;

        public override PropertyDescriptorCollection GetProperties() => GetProperties(null);

        public override PropertyDescriptorCollection GetProperties(Attribute[]? attributes)
        {
            var ranges = item is IRangeSeries && item.Items.Any(p => p.IsRange);
            var properties = TypeDescriptor.GetProperties(item, attributes).Cast<PropertyDescriptor>()
                .Where(p => p.IsBrowsable && (!p.IsReadOnly || (p.Name == "DataLabel" &&
                    item is ColumnSeries or LineSeries or ScatterSeries && !ranges)) && p.Name is not ("Items" or "Colors" or "PercentageFormatter"))
                .Where(p => bound || p.Name is not ("XMember" or "YMember" or "LowMember"))
                .Where(p => !p.Name.StartsWith("Pivot", StringComparison.Ordinal) ||
                    (bound && item is ColumnSeries or LineSeries or ScatterSeries or RadarSeries))
                .Where(p => ranges ? p.Name is not ("Stacking" or "StackGroup") : p.Name != "RangeLabels")
                .Where(p => item is not GaugeSeries || p.Name != "ExplodeDistance");
            return new PropertyDescriptorCollection(properties.ToArray(), true);
        }
    }
}
