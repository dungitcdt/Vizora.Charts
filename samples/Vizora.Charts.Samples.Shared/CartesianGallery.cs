using System;
using System.Linq;

namespace Vizora.Charts.Samples;

internal static class CartesianGallery
{
    public static void Populate(ChartModel chart, int mode, Random random, int revision)
    {
        switch (mode)
        {
            case 8:
                chart.Title = "Chênh lệch so với kế hoạch (triệu đồng)";
                var offices = new string[] {
                    "Trung tâm kinh doanh Hà Nội", "Chi nhánh Đà Nẵng",
                    "Khối kinh doanh doanh nghiệp TP. Hồ Chí Minh", "Văn phòng Cần Thơ",
                    "Chi nhánh Hải Phòng", "Văn phòng Bình Dương"
                };
                for (var i = 0; i < 2; i++)
                {
                    var values = i == 0 ? new[] { 32, 18, -14, 21, -9, 29 } : new[] { 43, -8, 24, 17, 14, 38 };
                    chart.Series.Add(new BarSeries
                    {
                        Name = $"Quý {i + 1}",
                        Items = offices.Select((o, j) => new ChartPoint(o, values[j] + Noise(6))).ToArray()
                    });
                }
                break;
            case 9:
            case 10:
            case 11:
            case 12:
                var horizontal = mode == 11 || mode == 12;
                var percent = mode == 10 || mode == 12;
                chart.Title = percent ? "Tỷ trọng doanh thu theo kênh" : "Doanh thu theo kênh (triệu đồng)";
                var channels = new string[] { "Cửa hàng", "Trực tuyến", "Đại lý" };
                var amounts = new int[][] {
                    new[] { 54, 66, 52, 74, 69, 83, 91, 85 },
                    new[] { 28, 34, 45, 36, 57, 53, 64, 78 },
                    new[] { 22, 21, 24, 39, 33, 45, 29, 49 }
                };
                for (var i = 0; i < channels.Length; i++)
                {
                    var s = horizontal ? new BarSeries() : new ColumnSeries();
                    s.Name = channels[i];
                    s.Stacking = percent ? StackMode.Percent : StackMode.Stacked;
                    s.Items = amounts[i].Select((v, j) => new ChartPoint($"T{j + 1:00}",
                        percent && j == 3 ? 0 : v + Noise(12))).ToArray();
                    chart.Series.Add(s);
                }
                break;
            case 13:
                chart.Title = "Dòng tiền thuần theo tháng (triệu đồng)";
                chart.Series.Add(new AreaSeries
                {
                    Name = "Dòng tiền thuần",
                    Items = Months(22, 34, 16, -14, 9, null, -23, -8, 26, 14, 39, 46)
                });
                break;
            case 14:
            case 15:
                var bubble = mode == 15;
                chart.Title = "Chi phí quảng cáo và doanh thu (triệu đồng)";
                for (var team = 0; team < 2; team++)
                {
                    var s = bubble
                        ? new BubbleSeries { Radius = 21, SizeFormatter = n => $"{n:0} đơn" }
                        : new ScatterSeries { Radius = 5 };
                    s.Name = team == 0 ? "Miền Bắc" : "Miền Nam";
                    s.Items = Enumerable.Range(0, bubble ? 7 : 22).Select(j =>
                    {
                        var x = 5 + j * (bubble ? 6 : 2) + team * (bubble ? 3 : 1);
                        var y = 18 + 3 * x + random.Next(-16, 17) + team * 27;
                        return new ChartPoint(x, y, random.Next(35, 340));
                    }).ToArray();
                    chart.Series.Add(s);
                }
                break;
            case 16:
                chart.Title = "Doanh thu và biên lợi nhuận";
                chart.Series.Add(new RoundedColumnSeries
                {
                    Name = "Doanh thu (triệu đồng)",
                    Items = Months(82, 110, 97, 125, 140, 119, 155, 181, 146, 164, 192, 220)
                });
                chart.SecondaryValueFormatter = v => $"{v:0.#}%";
                chart.Series.Add(new LineSeries
                {
                    Axis = ValueAxis.Secondary,
                    Name = "Biên lợi nhuận",
                    Color = 0x007961,
                    StrokeWidth = 3,
                    Items = Months(14, 17, 13, 19, 23, 17, 20, 24, 19, 22, 21, 26)
                });
                break;
            case 17:
                chart.Title = "Doanh thu theo vùng và kênh (triệu đồng)";
                for (var region = 0; region < 2; region++)
                {
                    for (var k = 0; k < 2; k++)
                    {
                        var area = region == 0 ? "Bắc" : "Nam";
                        chart.Series.Add(new ColumnSeries
                        {
                            Stacking = StackMode.Stacked,
                            StackGroup = area,
                            Name = area + (k == 0 ? " · Cửa hàng" : " · Online"),
                            Color = new[] { 0x305ac2, 0x82abff, 0x007b6f, 0x52cbb3 }[region * 2 + k],
                            Items = Enumerable.Range(1, 4).Select(q => new ChartPoint($"Quý {q}",
                                55 + q * 10 + region * 12 - k * 26 + random.Next(-17, 18))).ToArray()
                        });
                    }
                }

                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(mode));
        }

        return;

        int Noise(int amount) => revision == 0 ? 0 : random.Next(-amount, amount + 1);

        ChartPoint[] Months(params int?[] values) => values.Select((v, i) =>
            new ChartPoint($"T{i + 1:00}", v + Noise(5))).ToArray();
    }
}
