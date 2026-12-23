using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Linq;
using Vizora.Charts.Samples;
using Forms = System.Windows.Forms;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private sealed class BoundRow : INotifyPropertyChanged
    {
        private double amount;
        public string Name
        {
            get;
            set;
        } = "A";
        public double Amount
        {
            get => amount;
            set
            {
                amount = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Amount)));
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
    }

    private static void TestBinding()
    {
        var model = new ChartModel();
        Gallery.Update(model, Gallery.DataSourceMode, 0);
        var table = (DataTable)model.DataSource!;
        var sales = model.Series[0];
        var plan = model.Series[1];
        Check(sales.Items[0].Category == "T1" && sales.Items[0].Y == 75 && plan.Items[0].Y == 80,
            "Column and line share one table");
        var updates = 0;
        model.Changed += (_, _) => updates++;
        model.BeginUpdate();
        table.Rows[0]["Sales"] = DBNull.Value;
        table.Rows.Add("T7", 96, 88);
        model.EndUpdate();
        Check(updates == 1 && sales.Items[0].Y == null && plan.Items.Count == 7, "Batch and DBNull");
        table.Rows.RemoveAt(0);
        Check(sales.Items.Count == 6 && sales.Items[0].Category == "T2", "Table row deletion");
        table.DefaultView.Sort = "Month DESC";
        Check(sales.Items[0].Category == "T7", "DataView sorting");

        var style = ChartXml.Serialize(model, false);
        var copy = ChartXml.Deserialize(style);
        copy.DataSource = table.DefaultView;
        Check(copy.Series[0].Items.SequenceEqual(sales.Items), "Style-only XML rebinds to DataView");
        var editor = new ChartDesign(model);
        editor.Preview.Series[0].YMember = "Target";
        Check(editor.Preview.Series[0].Items[0].Y == 88 && sales.Items[0].Y == 96, "Detached binding preview");
        editor.Apply();
        Check(sales.Items[0].Y == 88 && model.DataSource == table, "Designer applies member mapping");
        sales.YMember = "Unknown";
        Check(model.DataBindingError?.Contains("Unknown") == true, "Report invalid member");
        sales.YMember = "Sales";
        Check(model.DataBindingError == null && sales.Items[0].Y == 96, "Recover after correcting member");
        var snapshot = ChartXml.Deserialize(ChartXml.Serialize(model));
        Check(snapshot.DataSource == null && snapshot.Series[0].Items.Count == 6, "XML saves points without live source");

        var row = new BoundRow { Amount = 9 };
        var rows = new ObservableCollection<BoundRow> { row };
        var line = new LineSeries { XMember = "Name", YMember = "Amount" };
        var manual = new LineSeries { Items = new[] { new ChartPoint("Manual", 100) } };
        model.BeginUpdate();
        model.Series.Clear();
        model.Series.Add(line);
        model.Series.Add(manual);
        model.DataSource = rows;
        model.EndUpdate();
        row.Amount = 12;
        Check(line.Items[0].Y == 12 && manual.Items[0].Y == 100, "Row notifications preserve unbound series");
        rows.Add(new BoundRow { Name = "B", Amount = 22 });
        rows.Remove(row);
        var previous = updates;
        row.Amount = 14;
        table.Rows.Add("T8", 75, 99);
        Check(previous == updates && line.Items.Single().Y == 22, "Old sources and removed rows detach");

        var list = new List<BoundRow> { row };
        model.DataSource = list;
        list.Add(new BoundRow { Name = "C", Amount = 24 });
        model.RefreshData();
        Check(line.Items.Count == 2, "Plain list refresh");
        model.DataSource = null;
        Check(line.Items.Count == 0 && manual.Items.Count == 1, "Detach only clears mapped series");

        var binding = new BindingList<BoundRow> { row };
        using var source = new Forms.BindingSource { DataSource = binding };
        using var forms = new WinForms.ChartControl { DataSource = source, Model = model };
        row.Amount = 36;
        Check(line.Items[0].Y == 36, "WinForms BindingSource");
        var wpf = new Wpf.ChartControl { Model = model };
        System.Windows.Data.BindingOperations.SetBinding(wpf, Wpf.ChartControl.DataSourceProperty,
            new System.Windows.Data.Binding { Source = rows });
        Check(line.Items.Single().Y == 22, "WPF DataSource dependency property");
        System.Windows.Data.BindingOperations.ClearBinding(wpf, Wpf.ChartControl.DataSourceProperty);
        Check(line.Items.Count == 0, "Clear WPF binding");

        var range = new ColumnSeries { XMember = "Day", LowMember = "Min", YMember = "Max" };
        model.Series.Clear();
        model.Series.Add(range);
        var day = new DateTime(2026, 6, 1);
        model.DataSource = new[] { new { Day = day, Min = -4, Max = 11 } };
        Check(range.Items.Single().Date == day && range.Items[0].Low == -4 && range.Items[0].High == 11,
            "Typed range binding and date axis");
        model.Series.Clear();
        var custom = new ChartModel { DataSource = binding };
        custom.Series.Add(new LineSeries { PointSelector = item => new ChartPoint("A", ((BoundRow)item).Amount * 2) });
        Check(custom.Series[0].Items.Single().Y == 72, "Custom point selector");
    }
}
