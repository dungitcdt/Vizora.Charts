using System;
using System.Linq;

namespace Vizora.Charts.Samples;

public static partial class Gallery
{
    public const int RangeAreaMode = 57;
    public const int HistogramMode = 58;
    public const int ParetoMode = 59;
    public const int BulletMode = 60;
    public const int ExportMode = 61;
    public const int LinkedMode = 62;
    public const int SelectorMode = 63;

    private static void Analysis(ChartModel chart, int mode, int revision)
    {
        var random = new Random(507 + revision);
        switch (mode)
        {
            case RangeAreaMode:
                chart.Title = "Biên độ nhiệt trong 14 ngày (°C)";
                chart.Series.Add(new AreaSeries
                {
                    Name = "Thấp nhất – cao nhất",
                    FillOpacity = 94,
                    Items = Enumerable.Range(1, 14).Select(i =>
                    {
                        var low = 18 + random.Next(6);
                        return ChartPoint.Range($"N{i}", low, low + random.Next(5, 11));
                    }).ToArray()
                });
                break;
            case HistogramMode:
                chart.Title = "Thời gian xử lý 500 đơn hàng (phút)";
                var samples = Enumerable.Range(0, 498)
                    .Select(_ => random.NextDouble() * 15 + random.NextDouble() * 15 + random.NextDouble() * 10);
                var histogram = ChartAnalysis.Histogram(samples.Concat(new[] { 0d, 40d }), 8);
                histogram.BorderWidth = 1;
                histogram.BorderColor = 0xffffff;
                chart.Series.Add(histogram);
                break;
            case ParetoMode:
                chart.Title = "Phân tích lỗi sản xuất";
                var causes = new[] { "Bao bì", "Bề mặt", "Lắp ráp", "Kích thước", "Vật liệu", "Khác" };
                var counts = new[] { 18, 56, 12, 34, 8, 4 };
                var pareto = ChartAnalysis.Pareto(causes.Select((cause, i) =>
                    new ChartPoint(cause, counts[i] + random.Next(5))));
                chart.Series.Add(pareto.Bars);
                chart.Series.Add(pareto.Cumulative);
                chart.AxisY2.Minimum = 0;
                chart.AxisY2.Maximum = 100;
                chart.AxisY2.Title = "Tích lũy (%)";
                chart.SharedTooltip = true;
                break;
            case BulletMode:
                chart.Title = "Hoàn thành kế hoạch (%)";
                chart.AxisY.Minimum = 0;
                chart.AxisY.Maximum = 120;
                chart.StripLines.Add(new StripLine { Start = 0, End = 60, Color = 0xEF4444, Opacity = .12 });
                chart.StripLines.Add(new StripLine { Start = 60, End = 90, Color = 0xF59E0B, Opacity = .17 });
                chart.StripLines.Add(new StripLine { Start = 90, End = 120, Color = 0x10B981, Opacity = .17 });
                chart.Series.Add(new BarSeries
                {
                    Name = "Thực hiện",
                    BulletTarget = 100,
                    WidthRatio = .38,
                    Items = new[] { "Hà Nội", "Đà Nẵng", "TP.HCM", "Cần Thơ" }
                        .Select((city, i) => new ChartPoint(city, new[] { 98, 68, 103, 45 }[i] + random.Next(14))).ToArray()
                });
                break;
            case LinkedMode:
                chart.Title = "Doanh thu theo quý (triệu đồng)";
                chart.Series.Add(new ColumnSeries
                {
                    Name = "Doanh thu",
                    Items = Enumerable.Range(1, 4).Select(i => new ChartPoint($"Q{i}", random.Next(180, 520))).ToArray()
                });
                break;
            default:
                chart.Title = "Doanh thu theo tháng (triệu đồng)";
                chart.Series.Add(new AreaSeries
                {
                    Name = "Doanh thu",
                    Items = Enumerable.Range(0, mode == SelectorMode ? 36 : 12).Select(i =>
                        new ChartPoint($"T{i % 12 + 1}/{24 + i / 12}", 95 + i * 4 + random.Next(60))).ToArray()
                });
                break;
        }
    }

    public static void Detail(ChartModel master, ChartModel detail, PointInfo? selection)
    {
        var point = selection?.Point;
        var total = point?.Y ?? master.Series[0].Items.Sum(p => p.Y ?? 0);
        var online = master.Series[0].Items.Select((p, i) =>
            point.HasValue && point.Value.Category != p.Category ? 0 : Math.Round((p.Y ?? 0) * (.2 + .05 * i))).Sum();
        detail.Title = "Kênh bán · " + (point?.Category ?? "Cả năm");
        if (detail.Series.Count == 0)
        {
            detail.Series.Add(new ColumnSeries { Name = "Triệu đồng", Color = 0x0D9488 });
        }
        detail.Series[0].Items = new[] { new ChartPoint("Online", online), new ChartPoint("Cửa hàng", total - online) };
    }
}
