using System;
using System.Collections.ObjectModel;
using System.Data;
using System.Linq;
using Vizora.Charts.Samples;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestPivot()
    {
        var model = new ChartModel();
        Gallery.Update(model, Gallery.PivotMode, 0);
        var template = (ColumnSeries)model.Series.Single();
        var table = (DataTable)model.DataSource!;
        double? First() => model.DisplaySeries[0].Items[0].Y;
        Check(model.DisplaySeries.Select(s => s.Name).SequenceEqual(new[] { "Miền Bắc", "Miền Trung", "Miền Nam" })
            && First() == 90 && model.DisplaySeries.All(s => s.Items.Count == 4), "Pivot sums duplicate region and month");

        foreach (var (mode, expected) in new[]
        {
            (PivotAggregation.Average, 45d),
            (PivotAggregation.Min, 32d),
            (PivotAggregation.Max, 58d),
            (PivotAggregation.Count, 2d),
            (PivotAggregation.Sum, 90d)
        })
        {
            template.PivotAggregation = mode;
            Check(First() == expected, "Pivot aggregation " + mode);
        }

        var renderer = new ChartRenderer();
        var canvas = new Probe();
        renderer.Draw(canvas, model, 850, 440);
        var b = canvas.Shapes[0].Bounds;
        var tip = renderer.HitTest(b.X + b.Width / 2, b.Y + b.Height / 2);
        Check(canvas.Shapes.Count == 12 && tip?.Contains("Miền Bắc") == true && tip.Contains("90"),
            "Pivot geometry and aggregate tooltip");

        var extra = table.Rows.Add("T2", "Đông", 40);
        Check(model.DisplaySeries.Count == 4 && model.DisplaySeries.Last().Items[0].Y == null &&
            model.DisplaySeries.Last().Items[1].Y == 40, "New pivot series aligned with missing month");
        template.PivotMissingAsZero = true;
        Check(model.DisplaySeries.Last().Items[0].Y == 0, "Pivot fills gaps on request");
        extra["Region"] = "Miền Bắc";
        Check(model.DisplaySeries.Count == 3 && model.DisplaySeries[0].Items[1].Y == 145, "Move between pivot groups");
        table.Rows.Remove(extra);
        Check(model.DisplaySeries[0].Items[1].Y == 105, "Remove pivot contribution");
        template.Stacking = StackMode.Stacked;
        Check(model.DisplaySeries.Cast<ColumnSeries>().All(s => s.Stacking == StackMode.Stacked), "Template updates all pivot groups");
        var design = new ChartDesign(model);
        design.Preview.Series[0].PivotAggregation = PivotAggregation.Average;
        Check(design.Preview.DisplaySeries[0].Items[0].Y == 45 && First() == 90, "Pivot preview is isolated");
        design.Apply();
        Check(First() == 45, "Pivot design applied");

        var xml = ChartXml.Serialize(model);
        var snapshot = ChartXml.Deserialize(xml);
        Check(snapshot.DisplaySeries.Count == 3 && snapshot.DisplaySeries[0].Items[0].Y == 45 &&
            ChartXml.Serialize(snapshot) == xml, "Offline XML preserves pivot groups");
        var restored = ChartXml.Deserialize(ChartXml.Serialize(model, false));
        restored.DataSource = table;
        Check(restored.DisplaySeries[0].Items[0].Y == 45, "Pivot style binds to a new source");
        template.PivotMember = "Unknown";
        Check(model.DataBindingError?.Contains("Unknown") == true, "Bad pivot field is reported");
        template.PivotMember = "Region";
        Check(model.DataBindingError == null && First() == 45, "Pivot recovers after correction");

        var rows = new ObservableCollection<BoundRow>
        {
            new BoundRow { Name = "A", Amount = 9 },
            new BoundRow { Name = "B", Amount = 4 }
        };
        var live = new ChartModel { DataSource = rows };
        live.Series.Add(new LineSeries
        {
            XMember = "Amount",
            YMember = "Name",
            PivotMember = "Name",
            PivotAggregation = PivotAggregation.Count
        });
        Check(live.DisplaySeries[0].Items[0].X == 4 && live.DisplaySeries[0].Items[1].Y == 1,
            "Sorted numeric domain and count of text values");
        rows[0].Amount = 4;
        Check(live.DisplaySeries.All(s => s.Items.Count == 1), "Pivot responds to item notifications");
        rows.Clear();
        Check(live.DisplaySeries.Count == 0, "Empty pivot clears series");
        renderer.Draw(new Probe(), live, 600, 360);
    }
}
