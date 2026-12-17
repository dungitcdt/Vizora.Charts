using System;
using System.Linq;

namespace Vizora.Charts.Samples;

public sealed class RoundedColumnSeries : ColumnSeries
{
    protected override BarGeometry CreateBarGeometry(BarGeometry b)
        => new(b.X, b.Y, b.Width, b.Height, 4);
}

public static class Gallery
{
    public const int DefaultMode = 2;
    public const int FirstInteractiveMode = 23;
    public const int FirstCircularMode = 18;
    public static readonly string[] Modes = {
        "Line", "Column", "Column + Line", "Cột âm / dương", "Line · ngày và điểm thiếu",
        "Line · trục số", "Dải dự báo + Line", "Dải min–max · điểm thiếu",
        "Bar · nhóm", "Column · xếp chồng", "Column · 100%",
        "Bar · xếp chồng", "Bar · 100%", "Area · điểm thiếu",
        "Scatter", "Bubble", "Column + Line · 2 trục Y", "Column · nhóm xếp chồng",
        "Doughnut · doanh thu", "Pie · cơ cấu chi phí", "Pie · lát nhỏ",
        "Doughnut · một lát", "Pie · tổng bằng 0",
        "Line · zoom và chọn điểm", "Line · 100.000 điểm"
    };
    public const string Hint = "Di chuột lên dải, điểm hoặc cột để xem giá trị. Chọn Đổi dữ liệu để cập nhật biểu đồ.";
    public static string GetHint(int mode) => mode switch
    {
        2 => "Bấm Phát lại để xem cột và đường xuất hiện. Bấm Đổi dữ liệu để xem doanh thu thay đổi.",
        8 => "Di chuột lên thanh để xem đầy đủ tên đơn vị và giá trị.",
        10 or 12 => "Di chuột lên từng phần để xem số tiền và tỷ trọng. Nhóm có tổng bằng 0 được để trống.",
        13 => "Tháng 6 thiếu dữ liệu. Phần dưới mốc 0 thể hiện dòng tiền âm.",
        14 => "Mỗi điểm là một cửa hàng. Trục ngang là chi phí quảng cáo, trục đứng là doanh thu.",
        15 => "Trục ngang là chi phí, trục đứng là doanh thu. Diện tích bong bóng tỷ lệ với số đơn.",
        16 => "Đọc doanh thu ở trục trái và biên lợi nhuận ở trục phải. Chọn Đổi dữ liệu để cập nhật.",
        17 => "Trong mỗi quý, cột trái là miền Bắc, cột phải là miền Nam. Mỗi cột gồm hai kênh bán hàng.",
        18 or 19 or 20 or 21 => "Bấm vào lát hoặc dòng trong bảng để chọn. Bấm lại để bỏ chọn.",
        22 => "Bấm Đổi dữ liệu để chuyển qua lại giữa tổng bằng 0 và dữ liệu có giá trị.",
        23 or 24 => "Cuộn để zoom, kéo để di chuyển. Bấm vào điểm hoặc dùng phím mũi tên để chọn.",
        _ => Hint
    };
    public static void Update(ChartModel chart, int mode, int revision)
    {
        var random = new Random(42 + revision);
        chart.BeginUpdate();
        try
        {
            chart.Series.Clear();
            chart.LabelFormatter = null;
            chart.ValueFormatter = null;
            chart.SecondaryValueFormatter = null;
            if (mode >= FirstInteractiveMode)
            {
                bool large = mode == 24;
                int count = large ? 100000 : 48;
                chart.Title = large ? "Tín hiệu · 100.000 điểm" : "Doanh thu theo ngày (triệu đồng)";
                if (!large) chart.LabelFormatter = p => p.Date.ToString("dd/MM");
                chart.ValueFormatter = v => v.ToString("0.##");
                chart.Series.Add(new LineSeries {
                    Name = large ? "Biên độ" : "Thực hiện", ShowMarkers = !large,
                    StrokeWidth = large ? 1.5 : 2.5,
                    Items = Enumerable.Range(0, count).Select(i => large
                        ? new ChartPoint(i, Math.Round(40 * Math.Sin(i * .00045 + revision) +
                            10 * Math.Sin(i * .004) + 2 * Math.Cos(i * .067), 2))
                        : new ChartPoint(new DateTime(2026, 1, 1).AddDays(i),
                            Math.Round(84 + i * 1.65 + 16 * Math.Sin(i * .43) + random.Next(-8, 9)))).ToArray()
                });
                return;
            }
            if (mode >= FirstCircularMode)
            {
                CircularGallery.Populate(chart, mode, random, revision);
                return;
            }
            if (mode >= 8)
            {
                CartesianGallery.Populate(chart, mode, random, revision);
                return;
            }
            double[] actual = { 82, 110, 97, 125, 140, 119, 155, 181, 146, 164, 192, 220 };
            var rows = actual.Select((value,i) => new {
                Month = $"T{i+1:00}", Index = i, Target = 97 + i * 10,
                Value = value + (revision == 0 ? 0 : random.Next(-35, 36))
            }).ToArray();
            chart.Title = mode switch
            {
                3 => "Chênh lệch so với kế hoạch (triệu đồng)",
                4 => "Doanh thu theo ngày (triệu đồng)",
                5 => "Doanh thu theo số đơn hàng (triệu đồng)",
                6 => "Dự báo và doanh thu thực tế (triệu đồng)",
                7 => "Chênh lệch so với kế hoạch năm 2026 (triệu đồng)",
                _ => "Doanh thu theo tháng (triệu đồng)"
            };
            if (mode == 6 || mode == 7)
            {
                var band = new RangeBandSeries
                {
                    Name = mode == 6 ? "Khoảng dự báo" : "Khoảng chênh lệch",
                    Color = 0x3976d5
                };
                if (mode == 6)
                {
                    double[] forecast = { 95, 105, 102, 128, 134, 136, 149, 163, 156, 173, 190, 201 };
                    band.Items = rows.SelectMany(r =>
                    {
                        var center = forecast[r.Index] + (revision == 0 ? 0 : random.Next(-12, 13));
                        return new[] {
                            new ChartPoint(r.Month, center - random.Next(12, 27)),
                            new ChartPoint(r.Month, center + random.Next(12, 27))
                        };
                    }).ToArray();
                    chart.Series.Add(band);
                    chart.Series.Add(new LineSeries {
                        Name = "Thực hiện", Color = 0x006e62, StrokeWidth = 3,
                        Items = ChartData.Map(rows, r => r.Month, r => r.Value)
                    });
                }
                else
                {
                    chart.LabelFormatter = p => $"T{p.Date.Month:00}";
                    band.Items = rows.SelectMany(r =>
                    {
                        var date = new DateTime(2026, r.Index + 1, 1);
                        if (r.Index == 5) return new[] { new ChartPoint(date, null) };
                        var delta = r.Value - r.Target;
                        return new[] {
                            new ChartPoint(date, delta - random.Next(8, 18)),
                            new ChartPoint(date, delta + random.Next(8, 18))
                        };
                    }).ToArray();
                    chart.Series.Add(band);
                }
                return;
            }
            if (mode == 3)
            {
                chart.Series.Add(new RoundedColumnSeries { Name = "Chênh lệch", Items = ChartData.Map(rows, r => r.Month, r => r.Value - r.Target) });
                return;
            }
            if (mode == 4)
            {
                chart.Series.Add(new LineSeries { Name = "Thực hiện", Items = ChartData.Map(rows,
                    r => new DateTime(2026, 1, 1).AddDays(r.Index), r => r.Index == 5 ? null : r.Value) });
                return;
            }
            if (mode == 5)
            {
                chart.Series.Add(new LineSeries { Name = "Thực hiện", Items = ChartData.Map(rows,
                    r => (double)(100 + r.Index * (10 + r.Index)), r => r.Value) });
                return;
            }
            SeriesBase first = mode == 0 ? new LineSeries() : new RoundedColumnSeries();
            first.Name = "Thực hiện";
            first.Items = ChartData.Map(rows, r => r.Month, r => r.Value);
            SeriesBase second = mode == 1 ? new RoundedColumnSeries() : new LineSeries();
            second.Name = "Kế hoạch";
            second.Items = ChartData.Map(rows, r => r.Month, r => r.Target);
            chart.Series.Add(first);
            chart.Series.Add(second);
        }
        finally { chart.EndUpdate(); }
    }
}
