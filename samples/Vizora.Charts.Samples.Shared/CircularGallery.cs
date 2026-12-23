using System;
using System.Linq;

namespace Vizora.Charts.Samples;

internal static class CircularGallery
{
    public static void Populate(ChartModel chart, int mode, Random random, int revision)
    {
        switch (mode)
        {
            case 18:
                chart.Title = "Doanh thu theo kênh bán hàng (triệu đồng)";
                chart.Series.Add(new DoughnutSeries
                {
                    Name = "Kênh bán hàng",
                    Items = Points(new[] { "Cửa hàng", "Trực tuyến", "Đại lý", "Đối tác", "Khác" },
                        480, 336, 192, 120, 72)
                });
                break;
            case 19:
                chart.Title = "Cơ cấu chi phí (triệu đồng)";
                chart.Series.Add(new PieSeries
                {
                    Name = "Khoản mục",
                    Items = Points(new[] { "Nhân sự", "Vận hành", "Tiếp thị", "Khác" }, 360, 200, 144, 96)
                });
                break;
            case 20:
                chart.Title = "Số đơn hàng theo khu vực";
                chart.Series.Add(new PieSeries
                {
                    Name = "Khu vực",
                    StartAngle = 25,
                    Items = Points(new[] { "Hà Nội", "TP. Hồ Chí Minh", "Đà Nẵng", "Cần Thơ", "Hải Phòng", "Nha Trang", "Khác" },
                        525, 301, 94, 55, 19, 5, 1)
                });
                break;
            case 21:
                chart.Title = "Trạng thái đơn hàng";
                chart.Series.Add(new DoughnutSeries
                {
                    Name = "Trạng thái",
                    HoleRatio = .68,
                    Items = Points(new[] { "Đang xử lý", "Đã giao", "Đã hủy" }, 0, 325, 0),
                    Colors = new[] { 0x3464da, 0x008573, 0xd54b72 }
                });
                break;
            case 22:
                chart.Title = "Đơn hàng theo kênh";
                chart.Series.Add(new PieSeries
                {
                    Name = "Kênh",
                    Items = Points(new[] { "Trực tuyến", "Cửa hàng" },
                        revision % 2 == 0 ? 0 : 120, revision % 2 == 0 ? 0 : 80)
                });
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(mode));
        }

        return;

        ChartPoint[] Points(string[] labels, params int[] amounts) => labels.Select((label, i) =>
            new ChartPoint(label, amounts[i] == 0 || revision == 0 ? amounts[i]
                : Math.Max(1, (int)Math.Round(amounts[i] * (.75 + random.NextDouble() * .5))))).ToArray();
    }
}
