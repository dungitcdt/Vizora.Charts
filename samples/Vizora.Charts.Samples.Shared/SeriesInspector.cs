using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Vizora.Charts.Samples;

public sealed class SeriesInspector : UserControl
{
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
        Controls.Add(grid);
        Controls.Add(selector);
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
        grid.SelectedObjects = selected.Select(item => (object)new EditableSeries(item)).ToArray();
    }

    // Exclude source collections and calculated layout flags from the live editor.
    private sealed class EditableSeries : CustomTypeDescriptor
    {
        private readonly SeriesBase item;

        public EditableSeries(SeriesBase item)
        {
            this.item = item;
        }

        public override object GetPropertyOwner(PropertyDescriptor pd) => item;

        public override PropertyDescriptorCollection GetProperties() => GetProperties(null);

        public override PropertyDescriptorCollection GetProperties(Attribute[]? attributes)
        {
            var ranges = item is ColumnSeries && item.Items.Any(p => p.IsRange);
            var properties = TypeDescriptor.GetProperties(item, attributes).Cast<PropertyDescriptor>()
                .Where(p => p.IsBrowsable && !p.IsReadOnly && p.Name is not ("Items" or "Colors" or "PercentageFormatter"))
                .Where(p => ranges ? p.Name is not ("Stacking" or "StackGroup") : p.Name != "RangeLabels")
                .Where(p => item is not GaugeSeries || p.Name != "ExplodeDistance");
            return new PropertyDescriptorCollection(properties.ToArray(), true);
        }
    }
}
