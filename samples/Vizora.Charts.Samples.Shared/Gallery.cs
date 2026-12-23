using System;
using System.Linq;

namespace Vizora.Charts.Samples;

public sealed class RoundedColumnSeries : ColumnSeries
{
    public RoundedColumnSeries()
    {
        CornerRadius = 4;
    }
}

public static partial class Gallery
{
    public const int DefaultMode = 2;
    public const int RadarMode = 25;
    public const int CandleMode = 26;
    public const int GaugeMode = 27;
    public const int SankeyMode = 28;
    public const int HeatMapMode = 29;
    public const int TreeMapMode = 30;
    public const int TreeMapHorizontalMode = 31;
    public const int TreeMapVerticalMode = 32;
    public const int WaterfallMode = 33;
    public const int FunnelMode = 34;
    public const int SplineMode = 35;
    public const int StepMode = 36;
    public const int SplineAreaMode = 37;
    public const int StackedAreaMode = 38;
    public const int PercentAreaMode = 39;
    public const int StyledColumnMode = 40;
    public const int StyledBarMode = 41;
    public const int NeckMode = 42;
    public const int PyramidMode = 43;
    public const int ExplodedPieMode = 44;
    public const int HalfRingMode = 45;
    public const int OhlcMode = 46;
    public const int RoundRadarMode = 47;
    public const int RangeBarMode = 48;
    public const int RangeColumnMode = 49;
    public const int DataSourceMode = 50;
    public const int PivotMode = 51;
    public const int GroupedColumnsMode = 52;

    public static bool SupportsZoom(int mode) => mode is CandleMode or WaterfallMode or OhlcMode
        or RangeBarMode or RangeColumnMode or DataSourceMode or PivotMode or GroupedColumnsMode
        or LabelsMode or ExploreMode or GuidesMode or DrillMode
        or RangeAreaMode or HistogramMode or ParetoMode or BulletMode or LinkedMode or SelectorMode or ExportMode
        or >= SplineMode and <= StyledBarMode ||
        mode < FirstCircularMode ||
        (mode >= FirstInteractiveMode && mode < RadarMode);

    public static bool SetPieLabels(ChartModel model, bool outside, bool lines)
    {
        if (model.Series.Count != 1 || model.Series[0] is not CircularSeries pie || pie is GaugeSeries)
        {
            return false;
        }

        pie.LabelPosition = outside ? PieLabelPosition.Outside : PieLabelPosition.Inside;
        pie.ShowLeaderLines = lines;
        return true;
    }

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
        "Line · zoom và chọn điểm", "Line · 100.000 điểm", "Radar · so sánh năng lực",
        "Candlestick · giá OHLC", "Multiple values gauge", "Sankey · luồng đơn hàng",
        "Heatmap · đơn theo giờ", "Treemap · Squarified",
        "Treemap · Horizontal", "Treemap · Vertical", "Waterfall · dòng tiền",
        "Funnel · phễu bán hàng", "Line · Spline", "Line · Step",
        "Area · Spline", "Area · xếp chồng", "Area · 100%",
        "Column · bo góc", "Bar · viền", "Funnel · cổ phễu", "Pyramid",
        "Pie · tách lát", "Doughnut · 180°", "OHLC · thanh giá", "Radar · lưới tròn",
        "Range Bar · lương", "Range Column · nhiệt độ", "DataSource · bảng dữ liệu",
        "Pivot · doanh thu vùng", "Column · 4 chuỗi, Y trái",
        "Nhãn · tô màu theo số", "Tooltip · đường dóng", "Trục Y · chỉ tiêu", "Drilldown · doanh thu",
        "Range Area · nhiệt độ", "Histogram · phân bố", "Pareto · nguyên nhân",
        "Bullet · mục tiêu", "Xuất SVG và PDF", "Biểu đồ liên kết", "Chọn khoảng thời gian"
    };
    public const string Hint = "Di chuột lên dải, điểm hoặc cột để xem giá trị. Chọn Đổi dữ liệu để cập nhật biểu đồ.";
    public static string GetHint(int mode) => mode switch
    {
        RangeAreaMode => "Rê chuột trên dải để xem nhiệt độ thấp nhất và cao nhất từng ngày.",
        HistogramMode => "Các cột đếm số đơn hàng theo khoảng thời gian xử lý. Khoảng cuối bao gồm cận trên.",
        ParetoMode => "Cột thể hiện số lỗi giảm dần. Đường tích lũy dùng trục phần trăm bên phải.",
        BulletMode => "Vạch đậm là chỉ tiêu. Chọn Thuộc tính để chỉnh BulletTarget.",
        ExportMode => "Bấm chuột phải vào biểu đồ và chọn Xuất SVG hoặc Xuất PDF.",
        LinkedMode => "Chọn một cột để xem doanh thu từng kênh. Bỏ chọn để xem tổng hợp.",
        SelectorMode => "Kéo hai thanh để chọn tháng bắt đầu và kết thúc. Chọn Toàn bộ để khôi phục.",
        LabelsMode => "Khoản lỗ màu đỏ, lãi màu xanh. Mở DataLabel trong bảng thuộc tính để chỉnh nhãn.",
        ExploreMode => "Bấm chú thích để ẩn hoặc hiện chuỗi. Rê chuột để so sánh ba kênh theo tháng.",
        GuidesMode => "Đường đứt là kế hoạch, dải xanh là vùng mục tiêu. Mở Thiết kế để đổi giới hạn và mốc.",
        DrillMode => "Bấm đúp vào cột để xem quý, tháng và chi tiết. Nhấn Backspace để quay lại.",
        GroupedColumnsMode => "Mỗi tháng có 4 cột cùng trục Y trái. Rê chuột xem từng chi nhánh hoặc bấm Đổi dữ liệu.",
        PivotMode => "Sửa dữ liệu để thêm vùng hoặc nhập trùng tháng và vùng. Đổi PivotAggregation để chọn phép tổng hợp.",
        DataSourceMode => "Bấm Sửa dữ liệu trong bảng Thuộc tính. Sửa, thêm hoặc xóa dòng để cập nhật cả cột và đường.",
        RangeBarMode or RangeColumnMode =>
            "Di chuột để xem hai đầu khoảng và độ chênh. Đổi RangeLabels trong bảng Thuộc tính để chỉnh nhãn.",
        StyledColumnMode or StyledBarMode => "Chỉnh WidthRatio, CornerRadius, BorderColor và BorderWidth ở bảng Thuộc tính.",
        NeckMode or PyramidMode => "Chiều cao tầng theo giá trị. Chọn Shape = Funnel để chỉnh NeckWidth và NeckHeight.",
        ExplodedPieMode or HalfRingMode => "Chỉnh StartAngle, SweepAngle, ExplodeDistance và CornerRadius ở bảng Thuộc tính.",
        OhlcMode => "Vạch trái là giá mở cửa, vạch phải là giá đóng cửa. Chuyển DisplayMode để xem dạng nến.",
        RoundRadarMode => "Chuỗi đầu tiên điều khiển GridShape. Chọn từng chuỗi để đổi MarkerType và FillOpacity.",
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
        RadarMode => "So sánh hai nhóm theo 6 tiêu chí trên thang 100. Rê chuột hoặc chọn từng đỉnh để xem điểm.",
        CandleMode => "Rê chuột lên thân hoặc râu nến để xem giá mở, cao nhất, thấp nhất và đóng. Cuộn để zoom.",
        SankeyMode => "Rê chuột lên dải để xem số đơn. Chọn nút để so sánh tổng đơn vào và ra.",
        HeatMapMode => "Rê chuột hoặc chọn ô để xem số đơn. Ô trống là khung giờ chưa có dữ liệu.",
        >= SplineMode and <= SplineAreaMode =>
            "Chọn chuỗi ở bảng Thuộc tính để chỉnh LineType, Tension, DashStyle và MarkerType.",
        StackedAreaMode or PercentAreaMode =>
            "Chọn Tất cả chuỗi ở bảng Thuộc tính để đổi Stacking cho cả nhóm vùng.",
        FunnelMode => "Tỷ lệ chuyển đổi được tính so với bước liền trước. Di chuột lên từng tầng để xem chi tiết.",
        WaterfallMode => "Nhãn xanh cho khoản tăng, đỏ cho khoản giảm. Rê chuột để xem số dư trước và sau giao dịch.",
        TreeMapMode or TreeMapHorizontalMode or TreeMapVerticalMode =>
            "Bấm ô để đi sâu vào nhóm. Quay lại hoặc Backspace để lên một cấp, Home để về tổng quan.",
        GaugeMode => "Mỗi vòng dùng thang 0–100. Bấm vào một vòng để chọn hoặc Đổi dữ liệu để so sánh.",
        _ => Hint
    };
    public static void UpdateData(ChartModel chart, int mode, int revision)
    {
        while (chart.DrillDepth > 0)
        {
            chart.DrillUp();
        }
        if (mode is DataSourceMode or PivotMode && chart.DataSource is System.Data.DataTable table)
        {
            var random = new Random(42 + revision);
            chart.BeginUpdate();
            try
            {
                foreach (System.Data.DataRow row in table.Rows)
                {
                    if (row.RowState != System.Data.DataRowState.Deleted)
                    {
                        row["Sales"] = random.Next(55, 156);
                        if (mode == DataSourceMode)
                        {
                            row["Target"] = random.Next(80, 131);
                        }
                    }
                }
            }
            finally
            {
                chart.EndUpdate();
            }
            return;
        }

        var next = new ChartModel();
        Update(next, mode, revision);
        chart.BeginUpdate();
        try
        {
            for (var i = 0; i < next.Series.Count; i++)
            {
                chart.Series[i].Items = next.Series[i].Items;
            }
        }
        finally
        {
            chart.EndUpdate();
        }
    }

    public static void Update(ChartModel chart, int mode, int revision)
    {
        var random = new Random(42 + revision);
        chart.BeginUpdate();
        try
        {
            chart.DataSource = null;
            chart.Series.Clear();
            chart.LabelFormatter = null;
            chart.ValueFormatter = null;
            chart.SecondaryValueFormatter = null;
            chart.RadarMaximum = null;

            ResetReport(chart);
            if (mode >= RangeAreaMode && mode <= SelectorMode)
            {
                Analysis(chart, mode, revision);
                return;
            }
            if (mode is LabelsMode or ExploreMode or GuidesMode or DrillMode)
            {
                Report(chart, mode, revision);
                return;
            }

            if (mode == GroupedColumnsMode)
            {
                chart.Title = "Doanh thu 4 chi nhánh theo tháng (triệu đồng)";
                AddBranch("Hà Nội", 0x2563EB, 125, 142, 133, 168, 154, 184);
                AddBranch("Đà Nẵng", 0x0D9488, 86, 94, 108, 102, 122, 137);
                AddBranch("TP.HCM", 0xEA850C, 156, 132, 175, 149, 190, 176);
                AddBranch("Cần Thơ", 0x8755D9, 65, 82, 76, 98, 113, 105);

                void AddBranch(string name, int color, params int[] sales)
                {
                    chart.Series.Add(new ColumnSeries
                    {
                        Name = name,
                        Axis = ValueAxis.Primary,
                        Stacking = StackMode.None,
                        Color = color,
                        WidthRatio = .86,
                        CornerRadius = 3,
                        Items = sales.Select((value, index) => new ChartPoint($"T{index + 1}",
                            value + (revision == 0 ? 0 : random.Next(-22, 23)))).ToArray()
                    });
                }

                return;
            }

            if (mode == PivotMode)
            {
                chart.Title = "Doanh thu theo tháng và khu vực (triệu đồng)";
                var table = new System.Data.DataTable("RevenueByRegion");
                table.Columns.Add("Month", typeof(string)).AllowDBNull = false;
                table.Columns.Add("Region", typeof(string)).AllowDBNull = false;
                table.Columns.Add("Sales", typeof(decimal));
                var regions = new[] { "Miền Bắc", "Miền Trung", "Miền Nam" };
                var amounts = new[,] { { 58, 63, 97 }, { 105, 82, 114 }, { 119, 72, 129 }, { 96, 88, 118 } };
                for (var month = 0; month < amounts.GetLength(0); month++)
                {
                    for (var region = 0; region < regions.Length; region++)
                    {
                        var change = revision == 0 ? 0 : random.Next(-18, 19);
                        table.Rows.Add($"T{month + 1}", regions[region], amounts[month, region] + change);
                    }
                }
                table.Rows.Add("T1", regions[0], 32);
                chart.DataSource = table;
                chart.Series.Add(new ColumnSeries
                {
                    Name = "Doanh thu",
                    XMember = "Month",
                    YMember = "Sales",
                    PivotMember = "Region",
                    PivotAggregation = PivotAggregation.Sum,
                    CornerRadius = 4
                });
                return;
            }

            if (mode == DataSourceMode)
            {
                chart.Title = "Doanh thu và kế hoạch (triệu đồng)";
                var table = new System.Data.DataTable("Revenue");
                table.Columns.Add("Month", typeof(string)).AllowDBNull = false;
                table.Columns.Add("Sales", typeof(decimal));
                table.Columns.Add("Target", typeof(decimal));
                var values = new[] { 75, 92, 84, 115, 108, 138 };
                for (var i = 0; i < values.Length; i++)
                {
                    table.Rows.Add($"T{i + 1}", values[i] + (revision == 0 ? 0 : random.Next(-20, 21)), 80 + i * 8);
                }
                chart.DataSource = table;
                chart.Series.Add(new ColumnSeries
                {
                    Name = "Doanh thu",
                    CornerRadius = 5,
                    XMember = "Month",
                    YMember = "Sales"
                });
                chart.Series.Add(new LineSeries
                {
                    Name = "Kế hoạch",
                    XMember = "Month",
                    YMember = "Target"
                });
                return;
            }

            if (mode == RangeBarMode)
            {
                chart.Title = "Khoảng lương theo vị trí (triệu đồng/tháng)";
                chart.Series.Add(new BarSeries
                {
                    Name = "Mức lương",
                    Color = 0x087c75,
                    CornerRadius = 7,
                    RangeLabels = RangeLabelMode.Bounds,
                    Items = new[]
                    {
                        Salary("Chuyên viên", 14, 23),
                        Salary("Kỹ sư", 18, 32),
                        Salary("Kỹ sư cấp cao", 30, 48),
                        Salary("Trưởng nhóm", 40, 59),
                        Salary("Quản lý", 48, 75)
                    }
                });
                return;

                ChartPoint Salary(string role, int low, int high)
                {
                    return revision == 0 ? ChartPoint.Range(role, low, high) :
                        ChartPoint.Range(role, low + random.Next(-3, 4), high + random.Next(-3, 4));
                }
            }

            if (mode == RangeColumnMode)
            {
                chart.Title = "Nhiệt độ thấp nhất và cao nhất (°C)";
                chart.LabelFormatter = p => p.Date.ToString("dd/MM");
                chart.ValueFormatter = value => value.ToString("0.#") + "°";
                var firstDay = new DateTime(2026, 6, 1);
                var lows = new[] { 21, 23, 25, 22, 19, 20, 23 };
                var highs = new[] { 30, 33, 36, 34, 28, 32, 35 };
                chart.Series.Add(new ColumnSeries
                {
                    Name = "Nhiệt độ",
                    CornerRadius = 6,
                    RangeLabels = RangeLabelMode.Bounds,
                    Items = lows.Select((low, i) => ChartPoint.Range(firstDay.AddDays(i),
                        low + (revision == 0 ? 0 : random.Next(-2, 3)),
                        highs[i] + (revision == 0 ? 0 : random.Next(-2, 3)))).ToArray()
                });
                return;
            }

            if (mode is StyledColumnMode or StyledBarMode)
            {
                chart.Title = "Doanh thu theo khu vực (triệu đồng)";
                var bars = mode == StyledBarMode ? new BarSeries() : new ColumnSeries();
                bars.Name = "Doanh thu";
                bars.WidthRatio = .78;
                bars.CornerRadius = mode == StyledBarMode ? 16 : 9;
                bars.BorderWidth = 2;
                bars.BorderColor = mode == StyledBarMode ? 0x087467 : 0x284bad;
                bars.Color = mode == StyledBarMode ? 0x60c9b0 : 0x739df5;
                var offices = new[] { "Hà Nội", "Đà Nẵng", "Cần Thơ", "TP.HCM", "Hải Phòng" };
                bars.Items = new[] { 82, 52, 45, 96, 61 }.Select((value, i) =>
                    new ChartPoint(offices[i], value + (revision == 0 ? 0 : random.Next(-15, 16)))).ToArray();
                chart.Series.Add(bars);
                return;
            }

            if (mode is ExplodedPieMode or HalfRingMode)
            {
                CircularGallery.Populate(chart, mode == HalfRingMode ? 18 : 19, random, revision);
                var slices = (CircularSeries)chart.Series[0];
                slices.CornerRadius = 8;
                slices.ExplodeDistance = mode == HalfRingMode ? 4 : 12;
                if (slices is DoughnutSeries ring)
                {
                    ring.StartAngle = 180;
                    ring.SweepAngle = 180;
                    ring.HoleRatio = .62;
                }
                return;
            }

            if (mode is >= SplineMode and <= PercentAreaMode)
            {
                chart.Title = mode switch
                {
                    PercentAreaMode => "Cơ cấu đơn hàng theo kênh",
                    StackedAreaMode => "Tổng đơn hàng theo kênh",
                    StepMode => "Tồn kho cuối ngày",
                    _ => "Đơn hàng theo tháng"
                };
                var names = new[] { "Cửa hàng", "Website", "Đại lý" };
                var counts = new[]
                {
                    new[] { 38, 55, 46, 67, 58, 82, 75, 94 },
                    new[] { 24, 20, 35, 29, 46, 33, 54, 48 },
                    new[] { 12, 19, 15, 22, 18, 31, 28, 37 }
                };
                var count = mode >= StackedAreaMode ? 3 : mode == SplineAreaMode ? 1 : 2;
                for (var i = 0; i < count; i++)
                {
                    var line = mode >= SplineAreaMode
                        ? new AreaSeries
                        {
                            FillOpacity = (byte)(count > 1 ? 155 : 80),
                            Stacking = mode == PercentAreaMode ? StackMode.Percent :
                                mode == StackedAreaMode ? StackMode.Stacked : StackMode.None
                        }
                        : new LineSeries();
                    line.Name = names[i];
                    line.LineType = mode == StepMode ? LineType.StepAfter : LineType.Spline;
                    line.Tension = .25;
                    line.DashStyle = i == 1 && count == 2 ? DashStyle.Dash : DashStyle.Solid;
                    line.MarkerType = i == 1 ? MarkerType.Square : MarkerType.Circle;
                    line.ShowMarkers = count < 3;
                    line.Items = counts[i].Select((value, j) => new ChartPoint(
                        (mode == StepMode ? "Ngày " : "T") + (j + 1),
                        revision == 0 ? value : value + random.Next(-9, 10))).ToArray();
                    chart.Series.Add(line);
                }
                return;
            }

            if (mode is FunnelMode or NeckMode or PyramidMode)
            {
                chart.Title = "Phễu chuyển đổi bán hàng";
                int Leads(int value) => revision == 0 ? value : random.Next(value * 8 / 10, value * 12 / 10);
                if (mode == PyramidMode)
                {
                    chart.Title = "Cơ cấu khách hàng theo hạng";
                    chart.Series.Add(new FunnelSeries
                    {
                        Shape = FunnelShape.Pyramid,
                        Name = "Khách hàng",
                        ShowPercentages = false,
                        Colors = new[] { 0x7458c8, 0x415ed2, 0x218ac8, 0x099b9c },
                        Items = new[]
                        {
                            new ChartPoint("Kim cương", Leads(130)),
                            new ChartPoint("Vàng", Leads(220)),
                            new ChartPoint("Bạc", Leads(320)),
                            new ChartPoint("Thành viên", Leads(550))
                        }
                    });
                    return;
                }
                chart.Series.Add(new FunnelSeries
                {
                    NeckWidth = mode == NeckMode ? .22 : 0,
                    NeckHeight = mode == NeckMode ? .23 : 0,
                    Name = "Khách hàng",
                    Colors = new[] { 0x344abb, 0x316cdb, 0x1997cf, 0x08a6a6, 0x099672 },
                    Items = new[]
                    {
                        new ChartPoint("Tiếp cận", 2500),
                        new ChartPoint("Quan tâm", Leads(1800)),
                        new ChartPoint("Tư vấn", Leads(1120)),
                        new ChartPoint("Báo giá", Leads(680)),
                        new ChartPoint("Chốt đơn", Leads(350))
                    }
                });
                return;
            }

            if (mode == WaterfallMode)
            {
                chart.Title = "Biến động dòng tiền (triệu đồng)";
                int Amount(int value) => revision == 0 ? value : value + random.Next(-16, 17);

                chart.Series.Add(new WaterfallSeries
                {
                    Name = "Dòng tiền",
                    LabelStyleProvider = label =>
                    {
                        if (label.Point.WaterfallKind != WaterfallPointKind.Change)
                        {
                            return null;
                        }

                        return label.Point.Y < 0
                            ? new SeriesLabelStyle(textColor: 0x9F1239, backgroundColor: 0xFFE4E6)
                            : new SeriesLabelStyle(textColor: 0x065F46, backgroundColor: 0xD1FAE5);
                    },
                    Items = new[]
                    {
                        ChartPoint.WaterfallStart("Đầu kỳ", 120),
                        new ChartPoint("Bán hàng", Amount(95)),
                        new ChartPoint("Nhập hàng", Amount(-65)),
                        ChartPoint.WaterfallSubtotal("Giữa kỳ"),
                        new ChartPoint("Thu nợ", Amount(52)),
                        new ChartPoint("Lương", Amount(-44)),
                        new ChartPoint("Thuế", Amount(-23)),
                        ChartPoint.WaterfallTotal("Cuối kỳ")
                    }
                });
                return;
            }

            if (mode is TreeMapMode or TreeMapHorizontalMode or TreeMapVerticalMode)
            {
                chart.Title = "Doanh thu theo nhóm sản phẩm (triệu đồng)";
                ChartPoint Product(string group, string name, int amount)
                {
                    var value = revision == 0 ? amount : random.Next(amount * 7 / 10, amount * 13 / 10);
                    return ChartPoint.Tile(group, name, value);
                }

                chart.Series.Add(new TreeMapSeries
                {
                    Layout = mode switch
                    {
                        TreeMapHorizontalMode => TreeMapLayout.Horizontal,
                        TreeMapVerticalMode => TreeMapLayout.Vertical,
                        _ => TreeMapLayout.Squarified
                    },
                    Name = "Doanh thu",
                    ShowPercentages = true,
                    Colors = new[] { 0x2357bc, 0x007968, 0x7940ac, 0xc75426 },
                    Items = new[]
                    {
                        Product("Điện tử/Di động", "Điện thoại", 320),
                        Product("Điện tử", "Máy tính", 215),
                        Product("Điện tử/Di động", "Máy tính bảng", 110),
                        Product("Gia dụng", "Tủ lạnh", 180),
                        Product("Gia dụng", "Máy giặt", 145),
                        Product("Gia dụng", "Máy lọc khí", 65),
                        Product("Âm thanh", "Tai nghe", 125),
                        Product("Âm thanh", "Loa", 85),
                        Product("Phụ kiện", "Bàn phím", 75),
                        Product("Phụ kiện", "Chuột", 65),
                        Product("Phụ kiện", "Cáp sạc", 60)
                    }
                });
                return;
            }

            if (mode == HeatMapMode)
            {
                chart.Title = "Số đơn hàng theo ngày và khung giờ";
                var days = new[] { "Thứ hai", "Thứ ba", "Thứ tư", "Thứ năm", "Thứ sáu", "Thứ bảy", "Chủ nhật" };
                var volumes = new[] { 6, 20, 40, 65, 82, 53, 34, 36, 48, 72, 89, 62 };
                var cells = new ChartPoint[days.Length * volumes.Length];
                for (var day = 0; day < days.Length; day++)
                {
                    for (var hour = 0; hour < volumes.Length; hour++)
                    {
                        var volume = day >= 5 && hour < 6 ? volumes[hour] * .58 : volumes[hour];
                        int? value = Math.Max(0, (int)volume + random.Next(-12, 12));
                        if (day == 6 && hour >= 10)
                        {
                            value = null;
                        }

                        cells[day * volumes.Length + hour] = ChartPoint.Cell($"{8 + hour:00}h", days[day], value);
                    }
                }

                chart.Series.Add(new HeatMapSeries
                {
                    Name = "Đơn hàng",
                    Items = cells,
                    Minimum = 0,
                    Maximum = 100
                });
                return;
            }

            if (mode == SankeyMode)
            {
                chart.Title = "Đơn hàng theo kênh bán, kho và hình thức giao";
                int Vary(int value) => revision == 0 ? value : value + random.Next(-18, 19);
                var webNorth = Vary(220);
                var webSouth = Vary(95);
                var appNorth = Vary(80);
                var appSouth = Vary(185);
                var store = Vary(120);
                var express = Vary(180);
                var pickup = Vary(140);
                chart.Series.Add(new SankeySeries
                {
                    Name = "Đơn hàng",
                    Items = new[]
                    {
                        new ChartPoint("Website", "Kho Bắc", webNorth),
                        new ChartPoint("Website", "Kho Nam", webSouth),
                        new ChartPoint("Ứng dụng", "Kho Bắc", appNorth),
                        new ChartPoint("Ứng dụng", "Kho Nam", appSouth),
                        new ChartPoint("Cửa hàng", "Kho Nam", store),
                        new ChartPoint("Kho Bắc", "Giao nhanh", express),
                        new ChartPoint("Kho Bắc", "Tiêu chuẩn", webNorth + appNorth - express),
                        new ChartPoint("Kho Nam", "Tiêu chuẩn", webSouth + appSouth + store - pickup),
                        new ChartPoint("Kho Nam", "Tự nhận", pickup)
                    }
                });
                return;
            }

            if (mode is CandleMode or OhlcMode)
            {
                chart.Title = "Giá giao dịch theo ngày";
                chart.LabelFormatter = p => p.Date.ToString("dd/MM");
                chart.ValueFormatter = value => value.ToString("0.##");
                var points = new ChartPoint[24];
                var previous = 105.0;

                for (var i = 0; i < points.Length; i++)
                {
                    var open = previous + random.Next(-2, 3);
                    var close = open + random.Next(-5, 8);
                    var high = Math.Max(open, close) + random.Next(1, 5);
                    var low = Math.Min(open, close) - random.Next(1, 5);
                    points[i] = new ChartPoint(new DateTime(2026, 4, i + 1), open, high, low, close);
                    previous = close;
                }

                chart.Series.Add(new CandlestickSeries
                {
                    Name = "Giá",
                    Items = points,
                    DisplayMode = mode == OhlcMode ? CandleDisplayMode.OHLC : CandleDisplayMode.Candlestick
                });
                return;
            }

            if (mode == GaugeMode)
            {
                chart.Title = "Tiến độ theo thành viên";
                chart.Series.Add(new GaugeSeries
                {
                    Colors = new[] { 0x2196f3, 0xf44336, 0x8bc34a },
                    Items = new[]
                    {
                        new ChartPoint("Vanesa", revision == 0 ? 30 : random.Next(10, 96)),
                        new ChartPoint("Charles", revision == 0 ? 50 : random.Next(10, 96)),
                        new ChartPoint("Ana", revision == 0 ? 70 : random.Next(10, 96))
                    }
                });
                return;
            }

            if (mode is RadarMode or RoundRadarMode)
            {
                chart.Title = "Năng lực theo nhóm";
                chart.RadarMaximum = 100;
                var labels = new[] { "Kỹ thuật", "Giao tiếp", "Sáng tạo", "Hợp tác", "Tổ chức", "Phân tích" };
                chart.Series.Add(Profile("Nhóm A", 94, 60, 86, 65, 72, 90));
                chart.Series.Add(Profile("Nhóm B", 58, 92, 65, 89, 87, 54));
                return;

                RadarSeries Profile(string name, params int[] scores) => new RadarSeries
                {
                    Name = name,
                    GridShape = mode == RoundRadarMode ? RadarGridShape.Circle : RadarGridShape.Polygon,
                    MarkerType = mode == RoundRadarMode
                        ? (name == "Nhóm A" ? MarkerType.Diamond : MarkerType.Square)
                        : MarkerType.Circle,
                    Items = labels.Select((label, i) => new ChartPoint(label,
                        revision == 0 ? scores[i] : random.Next(40, 101))).ToArray()
                };
            }
            if (mode >= FirstInteractiveMode)
            {
                var large = mode == 24;
                var count = large ? 100000 : 48;
                chart.Title = large ? "Tín hiệu · 100.000 điểm" : "Doanh thu theo ngày (triệu đồng)";
                if (!large)
                {
                    chart.LabelFormatter = p => p.Date.ToString("dd/MM");
                }

                chart.ValueFormatter = v => v.ToString("0.##");
                chart.Series.Add(new LineSeries
                {
                    Name = large ? "Biên độ" : "Thực hiện",
                    ShowMarkers = !large,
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
            var actual = new double[] { 82, 110, 97, 125, 140, 119, 155, 181, 146, 164, 192, 220 };
            var rows = actual.Select((value, i) => new
            {
                Month = $"T{i + 1:00}",
                Index = i,
                Target = 97 + i * 10,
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
                    var forecast = new double[] { 95, 105, 102, 128, 134, 136, 149, 163, 156, 173, 190, 201 };
                    band.Items = rows.SelectMany(r =>
                    {
                        var center = forecast[r.Index] + (revision == 0 ? 0 : random.Next(-12, 13));
                        return new[] {
                            new ChartPoint(r.Month, center - random.Next(12, 27)),
                            new ChartPoint(r.Month, center + random.Next(12, 27))
                        };
                    }).ToArray();
                    chart.Series.Add(band);
                    chart.Series.Add(new LineSeries
                    {
                        Name = "Thực hiện",
                        Color = 0x006e62,
                        StrokeWidth = 3,
                        Items = ChartData.Map(rows, r => r.Month, r => r.Value)
                    });
                }
                else
                {
                    chart.LabelFormatter = p => $"T{p.Date.Month:00}";
                    band.Items = rows.SelectMany(r =>
                    {
                        var date = new DateTime(2026, r.Index + 1, 1);
                        if (r.Index == 5)
                        {
                            return new[] { new ChartPoint(date, null) };
                        }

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
                chart.Series.Add(new LineSeries
                {
                    Name = "Thực hiện",
                    Items = ChartData.Map(rows,
                    r => new DateTime(2026, 1, 1).AddDays(r.Index), r => r.Index == 5 ? null : r.Value)
                });
                return;
            }
            if (mode == 5)
            {
                chart.Series.Add(new LineSeries
                {
                    Name = "Thực hiện",
                    Items = ChartData.Map(rows,
                    r => (double)(100 + r.Index * (10 + r.Index)), r => r.Value)
                });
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
        finally
        {
            chart.EndUpdate();
        }
    }
}
