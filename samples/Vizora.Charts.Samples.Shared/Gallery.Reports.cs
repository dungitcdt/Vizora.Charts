using System;
using System.Linq;

namespace Vizora.Charts.Samples;

public static partial class Gallery
{
    public const int LabelsMode = 53;
    public const int ExploreMode = 54;
    public const int GuidesMode = 55;
    public const int DrillMode = 56;

    private static void ResetReport(ChartModel chart)
    {
        chart.Legend.Interactive = false;
        chart.ShowDataTable = false;
        chart.Crosshair = false;
        chart.SharedTooltip = false;
        chart.DrillDownProvider = null;
        chart.StripLines.Clear();
        chart.ConstantLines.Clear();
        chart.AxisX.AutoRotate = false;
        chart.AxisY.Title = "";
        chart.AxisY2.Title = "";
        chart.AxisY2.Minimum = null;
        chart.AxisY2.Maximum = null;
        chart.AxisY.Minimum = null;
        chart.AxisY.Maximum = null;
        chart.AxisY.Interval = null;
        chart.AxisY.GridDashStyle = ChartDashStyle.Solid;
    }

    private static void Report(ChartModel chart, int mode, int revision)
    {
        var random = new Random(142 + revision);
        ChartPoint[] Months(params int[] values) => values.Select((amount, index) =>
            new ChartPoint($"T{index + 1}", amount + (revision == 0 ? 0 : random.Next(-9, 10)))).ToArray();

        if (mode == LabelsMode)
        {
            chart.Title = "Lợi nhuận theo tháng (triệu đồng)";
            var bars = new ColumnSeries
            {
                Name = "Lợi nhuận",
                CornerRadius = 4,
                Items = Months(64, 85, -32, 71, 109, -18, 90, 117),
                BelowThresholdColor = 0xE05263,
                AboveThresholdColor = 0x079B83,
                LabelStyleProvider = label => label.Point.Y < 0
                    ? new SeriesLabelStyle(0x991B1B, 0xFEE2E2)
                    : new SeriesLabelStyle(0x065F46, 0xD1FAE5)
            };
            bars.DataLabel.Visible = true;
            bars.DataLabel.Format = "+0;-0;0";
            chart.Series.Add(bars);
            return;
        }

        if (mode == ExploreMode)
        {
            chart.Title = "Doanh thu theo kênh (triệu đồng)";
            chart.Legend.Interactive = true;
            chart.Crosshair = true;
            chart.SharedTooltip = true;
            chart.ShowDataTable = true;
            chart.Series.Add(new ColumnSeries { Name = "Cửa hàng", Items = Months(68, 94, 77, 86, 105, 126) });
            chart.Series.Add(new ColumnSeries { Name = "Đại lý", Items = Months(48, 77, 58, 73, 82, 74) });
            chart.Series.Add(new LineSeries
            {
                Name = "Trực tuyến",
                Color = 0xDA651C,
                ShowMarkers = true,
                Items = Months(112, 138, 126, 145, 174, 163)
            });
            return;
        }

        if (mode == GuidesMode)
        {
            chart.Title = "Sản lượng và tỷ lệ đạt chuẩn";
            chart.AxisY.Title = "Sản lượng (tấn)";
            chart.AxisY.Minimum = 0;
            chart.AxisY.Maximum = 200;
            chart.AxisY.Interval = 40;
            chart.AxisY.GridDashStyle = ChartDashStyle.Dot;
            chart.AxisY2.Title = "Tỷ lệ đạt chuẩn (%)";
            chart.SecondaryValueFormatter = v => v.ToString("0.#") + "%";
            chart.StripLines.Add(new StripLine { Start = 120, End = 170, Color = 0x10B981 });
            chart.ConstantLines.Add(new ConstantLine { Value = 120, Text = "Kế hoạch {value} tấn", Color = 0xE67B1E });
            chart.Series.Add(new ColumnSeries { Name = "Sản lượng", Items = Months(95, 107, 135, 113, 157, 144) });
            chart.Series.Add(new LineSeries
            {
                Name = "Đạt chuẩn",
                Axis = ValueAxis.Secondary,
                ShowMarkers = true,
                Items = Months(76, 83, 79, 88, 85, 90)
            });
            return;
        }

        chart.Title = "Doanh thu năm (triệu đồng)";
        chart.ShowDataTable = true;
        chart.Series.Add(Revenue("Doanh thu", new[] { "2023", "2024", "2025", "2026" },
            new[] { 1152, 1428, 1344, 1824 }.Select(v => v + revision * 24).ToArray()));
        chart.DrillDownProvider = info =>
        {
            var value = (int)info.Point.Y!.Value;
            var name = info.Point.Category!;
            if (chart.DrillDepth == 0)
            {
                var part = value / 12;
                return new DrillLevel($"Doanh thu {name} (triệu đồng)", Revenue(name,
                    new[] { "Quý 1", "Quý 2", "Quý 3", "Quý 4" },
                    new[] { part * 2, part * 3, part * 3, part * 4 }));
            }
            if (chart.DrillDepth == 1)
            {
                var first = (int.Parse(name.Substring(4)) - 1) * 3 + 1;
                var part = value / 3;
                var period = info.Series.Name + " · " + name;
                return new DrillLevel(period + " (triệu đồng)", Revenue(period,
                    Enumerable.Range(first, 3).Select(i => "T" + i).ToArray(),
                    new[] { part - 12, part + 4, value - 2 * part + 8 }));
            }
            return null;
        };

        ColumnSeries Revenue(string name, string[] labels, int[] values)
        {
            var series = new ColumnSeries
            {
                Name = name,
                CornerRadius = 4,
                Items = labels.Select((text, i) => new ChartPoint(text, values[i])).ToArray()
            };
            series.DataLabel.Visible = true;
            series.DataLabel.Position = LabelPosition.InsideEnd;
            series.DataLabel.TextColor = 0xFFFFFF;
            return series;
        }
    }

    public static string Detail(PointInfo info)
    {
        var total = info.Point.Y!.Value;
        var store = Math.Round(total * .62);
        return $"{info.Series.Name} · {info.Point.Category}\n\nCửa hàng    {store:N0} triệu đồng\n" +
            $"Trực tuyến    {total - store:N0} triệu đồng\n\nTổng    {total:N0} triệu đồng";
    }
}
