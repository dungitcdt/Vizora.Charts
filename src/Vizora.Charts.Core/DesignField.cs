using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Vizora.Charts;

// The editor and the XML reader use the same closed set of writable properties.
internal sealed partial class DesignField
{
    internal string Key
    {
        get;
    }

    internal string Label
    {
        get;
    }

    internal string[]? Choices
    {
        get;
    }

    internal string[]? Captions
    {
        get;
    }

    internal string Value => read();
    private readonly Func<string> read;
    private readonly Action<string> write;

    internal DesignField(string key, string label, Func<string> get, Action<string> set,
        string[]? choices = null, string[]? captions = null)
    {
        Key = key;
        Label = label;
        read = get;
        write = set;
        Choices = choices;
        Captions = captions;
    }

    internal void Set(string value)
    {
        if (Choices != null && !Choices.Contains(value))
        {
            throw new FormatException(Label);
        }

        try
        {
            write(value);
        }
        catch (Exception e) when (e is ArgumentException or OverflowException or FormatException)
        {
            throw new FormatException($"Invalid value for {Key}.", e);
        }
    }

    private static DesignField Toggle(string key, string label, Func<bool> get, Action<bool> set)
        => new(key, label, () => XmlConvert.ToString(get()), v => set(XmlConvert.ToBoolean(v)),
            new[] { "true", "false" }, new[] { "Bật", "Tắt" });

    private static DesignField Number(string key, string label, Func<double> get, Action<double> set)
        => new(key, label, () => XmlConvert.ToString(get()), v => set(XmlConvert.ToDouble(v)));

    private static DesignField Choice<T>(string key, string label, Func<T> get, Action<T> set,
        params string[] captions) where T : struct, Enum
        => new(key, label, () => get().ToString(), v => set((T)Enum.Parse(typeof(T), v)),
            Enum.GetNames(typeof(T)), captions);

    internal static string Hex(int value) => $"#{value:X6}";

    internal static int ParseColor(string text)
    {
        if (text.Length != 7 || text[0] != '#' || !text.Skip(1).All(Uri.IsHexDigit))
        {
            throw new FormatException("Use #RRGGBB colors.");
        }

        return Convert.ToInt32(text.Substring(1), 16);
    }

    private static DesignField Color(string key, string label, Func<int?> get, Action<int?> set)
        => new(key, label + " (#RRGGBB)", () => get() is int c ? Hex(c) : "",
            v => set(v.Length == 0 ? null : ParseColor(v)));

    internal static IEnumerable<DesignField> General(ChartModel model)
    {
        yield return new DesignField("Title", "Tiêu đề", () => model.Title, v => model.Title = v);
        yield return new DesignField(nameof(model.XAxisLabelMaxLength), "Ký tự trục X (0 = tự động)",
            () => XmlConvert.ToString(model.XAxisLabelMaxLength),
            v => model.XAxisLabelMaxLength = XmlConvert.ToInt32(v));
        yield return Choice(nameof(model.PixelSnapping), "Căn theo pixel", () => model.PixelSnapping,
            v => model.PixelSnapping = v, "Tắt", "Tự động", "Luôn bật");
        yield return Toggle("SharedTooltip", "Tooltip chung", () => model.SharedTooltip, v => model.SharedTooltip = v);
        yield return Toggle("Crosshair", "Đường dóng", () => model.Crosshair, v => model.Crosshair = v);
        yield return Toggle("ShowDataTable", "Bảng dữ liệu", () => model.ShowDataTable, v => model.ShowDataTable = v);
        yield return new DesignField(nameof(model.NumberFormat), "Định dạng số",
            () => model.NumberFormat, v => model.NumberFormat = v);
        yield return Toggle(nameof(model.HideZeroValues), "Ẩn giá trị bằng 0",
            () => model.HideZeroValues, v => model.HideZeroValues = v);
        yield return new DesignField(nameof(model.DateFormat), "Định dạng ngày",
            () => model.DateFormat, v => model.DateFormat = v);
        yield return new DesignField(nameof(model.ScaledNumberFormat), "Định dạng số sau khi chia",
            () => model.ScaledNumberFormat, v => model.ScaledNumberFormat = v);
        yield return new DesignField(nameof(model.ScaleColumns), "Cột được chia (* = tất cả)",
            () => model.ScaleColumns, v => model.ScaleColumns = v);
        var units = Enum.GetValues(typeof(BravoNumericScaleUnitEnum)).Cast<BravoNumericScaleUnitEnum>();
        var captions = units.Select(unit => unit == BravoNumericScaleUnitEnum.None
            ? "Giữ nguyên" : model.Localization.Format(ChartTextKey.DesignerDivisor, unit.GetDivisor())).ToArray();
        yield return Choice(nameof(model.NumericScaleUnit), "Đơn vị hiển thị",
            () => model.NumericScaleUnit, v => model.NumericScaleUnit = v, captions);
        yield return new DesignField(nameof(model.SecondaryNumericScaleUnit), "Đơn vị trục phụ",
            () => model.SecondaryNumericScaleUnit?.ToString() ?? "",
            v => model.SecondaryNumericScaleUnit = v == "" ? null
                : (BravoNumericScaleUnitEnum)Enum.Parse(typeof(BravoNumericScaleUnitEnum), v),
            new[] { "" }.Concat(units.Select(unit => unit.ToString())).ToArray(),
            new[] { "Theo biểu đồ" }.Concat(captions).ToArray());
        if (model.Series.Any(s => s is RadarSeries))
        {
            yield return new DesignField("RadarMaximum", "Giới hạn Radar",
                () => model.RadarMaximum is double n ? XmlConvert.ToString(n) : "",
                v => model.RadarMaximum = v == "" ? null : XmlConvert.ToDouble(v));
        }
    }

    internal static IEnumerable<DesignField> Legend(ChartLegend legend)
    {
        yield return Toggle("Interactive", "Bấm để ẩn/hiện chuỗi", () => legend.Interactive, v => legend.Interactive = v);
        yield return Toggle("Visible", "Hiện chú thích", () => legend.Visible, v => legend.Visible = v);
        yield return Choice("Position", "Vị trí", () => legend.Position, v => legend.Position = v,
            "Tự động", "Trên", "Dưới", "Trái", "Phải");
        yield return new DesignField("FontFamily", "Phông chữ", () => legend.FontFamily, v => legend.FontFamily = v);
        yield return Number("FontSize", "Cỡ chữ (0 = tự động)", () => legend.FontSize, v => legend.FontSize = v);
        yield return FontStyle("Bold", "Đậm", () => legend.BoldOverride, v => legend.BoldOverride = v);
        yield return FontStyle("Italic", "Nghiêng", () => legend.ItalicOverride, v => legend.ItalicOverride = v);
        yield return Color("TextColor", "Màu chữ", () => legend.TextColor, v => legend.TextColor = v);
    }

    private static DesignField FontStyle(string key, string label, Func<bool?> get, Action<bool?> set)
        => new(key, label, () => get() is bool b ? XmlConvert.ToString(b) : "",
            v => set(v == "" ? null : XmlConvert.ToBoolean(v)),
            new[] { "", "true", "false" }, new[] { "Theo biểu đồ", "Bật", "Tắt" });

    internal static IEnumerable<DesignField> Series(SeriesBase series)
    {
        yield return new DesignField("Name", "Tên chuỗi", () => series.Name, v => series.Name = v);
        yield return new DesignField("XMember", "Trường trục X", () => series.XMember, v => series.XMember = v);
        yield return new DesignField("YMember", "Trường giá trị", () => series.YMember, v => series.YMember = v);
        if (series is not SankeySeries and not RadarSeries)
        {
            yield return Number("ColorThreshold", "Ngưỡng", () => series.ColorThreshold, v => series.ColorThreshold = v);
            yield return Color("BelowThresholdColor", "Dưới ngưỡng", () => series.BelowThresholdColor, v => series.BelowThresholdColor = v);
            yield return Color("AboveThresholdColor", "Từ ngưỡng", () => series.AboveThresholdColor, v => series.AboveThresholdColor = v);
        }
        if (series is ColumnSeries or LineSeries or ScatterSeries)
        {
            foreach (var field in Labels(series.DataLabel))
            {
                yield return field;
            }
        }
        if (PivotTable.Supports(series))
        {
            yield return new DesignField("PivotMember", "Trường nhóm", () => series.PivotMember, v => series.PivotMember = v);
            yield return Choice("PivotAggregation", "Tổng hợp", () => series.PivotAggregation,
                v => series.PivotAggregation = v, "Tổng", "Trung bình", "Nhỏ nhất", "Lớn nhất", "Đếm");
            yield return Toggle("PivotMissingAsZero", "Ô trống bằng 0", () => series.PivotMissingAsZero,
                v => series.PivotMissingAsZero = v);
        }
        if (series is IRangeSeries range)
        {
            yield return new DesignField("LowMember", "Trường cận dưới", () => range.LowMember, v => range.LowMember = v);
        }

        if (series is HeatMapSeries heat)
        {
            yield return Color("LowColor", "Màu thấp", () => heat.LowColor,
                v => heat.LowColor = v ?? throw new FormatException());
            yield return Color("MiddleColor", "Màu giữa", () => heat.MiddleColor,
                v => heat.MiddleColor = v ?? throw new FormatException());
            yield return Color("HighColor", "Màu cao", () => heat.HighColor,
                v => heat.HighColor = v ?? throw new FormatException());
            yield return new DesignField("Minimum", "Cận dưới (trống = tự động)",
                () => heat.Minimum is double min ? XmlConvert.ToString(min) : "",
                v => heat.Minimum = v == "" ? null : XmlConvert.ToDouble(v));
            yield return new DesignField("Maximum", "Cận trên (trống = tự động)",
                () => heat.Maximum is double max ? XmlConvert.ToString(max) : "",
                v => heat.Maximum = v == "" ? null : XmlConvert.ToDouble(v));
            yield return Number("CellGap", "Khoảng cách ô", () => heat.CellGap, v => heat.CellGap = v);
            yield return Number("CornerRadius", "Bo góc", () => heat.CornerRadius, v => heat.CornerRadius = v);
            yield return Toggle("ShowValues", "Hiện giá trị", () => heat.ShowValues, v => heat.ShowValues = v);
            yield break;
        }

        var colorName = series is CandlestickSeries ? "Màu tăng" : series is WaterfallSeries ? "Màu tổng" : "Màu";
        yield return Color("Color", colorName, () => series.Color, v => series.Color = v);
        if (series is TreeMapSeries tree)
        {
            yield return Choice("Layout", "Kiểu bố cục", () => tree.Layout, v => tree.Layout = v,
                "Squarified", "Horizontal", "Vertical");
            yield return Toggle("DrillDownEnabled", "Đi sâu vào nhóm (drilldown)",
                () => tree.DrillDownEnabled, v => tree.DrillDownEnabled = v);
            yield return new DesignField("Colors", "Bảng màu (#RRGGBB, #RRGGBB)",
                () => string.Join(",", tree.Colors.Select(Hex)),
                v => tree.Colors = v == "" ? Array.Empty<int>() : v.Split(',').Select(c => ParseColor(c.Trim())).ToArray());
            yield return Number("TileGap", "Khoảng cách ô", () => tree.TileGap, v => tree.TileGap = v);
            yield return Number("CornerRadius", "Bo góc", () => tree.CornerRadius, v => tree.CornerRadius = v);
            yield return Toggle("ShowLabels", "Tên ô", () => tree.ShowLabels, v => tree.ShowLabels = v);
            yield return Toggle("ShowGroupLabels", "Tên nhóm", () => tree.ShowGroupLabels, v => tree.ShowGroupLabels = v);
            yield return Toggle("ShowValues", "Giá trị", () => tree.ShowValues, v => tree.ShowValues = v);
            yield return Toggle("ShowPercentages", "Tỷ trọng trong tổng", () => tree.ShowPercentages, v => tree.ShowPercentages = v);
            yield break;
        }

        if (series is FunnelSeries funnel)
        {
            yield return new DesignField("Colors", "Bảng màu (#RRGGBB, #RRGGBB)",
                () => string.Join(",", funnel.Colors.Select(Hex)),
                v => funnel.Colors = v == "" ? Array.Empty<int>() : v.Split(',').Select(c => ParseColor(c.Trim())).ToArray());
            yield return Choice("Shape", "Hình dạng", () => funnel.Shape, v => funnel.Shape = v,
                "Phễu", "Kim tự tháp");
            yield return Number("NeckWidth", "Rộng cổ phễu (0–1)", () => funnel.NeckWidth, v => funnel.NeckWidth = v);
            yield return Number("NeckHeight", "Cao cổ phễu (0–<1)", () => funnel.NeckHeight, v => funnel.NeckHeight = v);
            yield return Number("StageGap", "Khoảng cách tầng", () => funnel.StageGap, v => funnel.StageGap = v);
            yield return Toggle("ShowLabels", "Tên giai đoạn", () => funnel.ShowLabels, v => funnel.ShowLabels = v);
            yield return Toggle("ShowValues", "Giá trị", () => funnel.ShowValues, v => funnel.ShowValues = v);
            yield return Toggle("ShowPercentages", "Tỷ lệ so với bước trước", () => funnel.ShowPercentages,
                v => funnel.ShowPercentages = v);
            yield break;
        }

        if (series is SankeySeries flow)
        {
            yield return new DesignField("Colors", "Bảng màu (#RRGGBB, #RRGGBB)",
                () => string.Join(",", flow.Colors.Select(Hex)),
                v => flow.Colors = v == "" ? Array.Empty<int>() : v.Split(',').Select(c => ParseColor(c.Trim())).ToArray());
            yield return Number("NodeWidth", "Độ rộng nút", () => flow.NodeWidth, v => flow.NodeWidth = v);
            yield return Number("NodeGap", "Khoảng cách nút", () => flow.NodeGap, v => flow.NodeGap = v);
            yield return new DesignField("LinkOpacity", "Độ đậm dải (0–255)",
                () => XmlConvert.ToString(flow.LinkOpacity), v => flow.LinkOpacity = XmlConvert.ToByte(v));
            yield return Toggle("ShowLabels", "Tên nút", () => flow.ShowLabels, v => flow.ShowLabels = v);
            yield return Toggle("ShowValues", "Giá trị", () => flow.ShowValues, v => flow.ShowValues = v);
            yield break;
        }

        if (series is WaterfallSeries changes)
        {
            yield return Color("IncreaseColor", "Màu tăng", () => changes.IncreaseColor,
                v => changes.IncreaseColor = v ?? throw new FormatException());
            yield return Color("DecreaseColor", "Màu giảm", () => changes.DecreaseColor,
                v => changes.DecreaseColor = v ?? throw new FormatException());
        }

        if (series is not CircularSeries and not RadarSeries)
        {
            yield return Choice("Axis", "Trục Y", () => series.Axis, v => series.Axis = v, "Chính", "Phụ", "Y3", "Y4");
        }

        if (series is BarSeries bar)
        {
            yield return Optional("BulletTarget", "Mục tiêu Bullet", () => bar.BulletTarget, v => bar.BulletTarget = v);
        }
        if (series is ColumnSeries column)
        {
            yield return Choice("RangeLabels", "Nhãn khoảng", () => column.RangeLabels, v => column.RangeLabels = v,
                "Ẩn", "Hai đầu", "Độ chênh");
            yield return Toggle("FillCategoryBand", "Lấp đầy nhóm", () => column.FillCategoryBand,
                v => column.FillCategoryBand = v);
            yield return Number("WidthRatio", "Độ rộng (0–1)", () => column.WidthRatio, v => column.WidthRatio = v);
            yield return Number("CornerRadius", "Bo góc", () => column.CornerRadius, v => column.CornerRadius = v);
            yield return Color("BorderColor", "Màu viền", () => column.BorderColor, v => column.BorderColor = v);
            yield return Number("BorderWidth", "Độ dày viền", () => column.BorderWidth, v => column.BorderWidth = v);
            yield return Choice("Stacking", "Xếp chồng", () => column.Stacking, v => column.Stacking = v,
                "Không", "Cộng dồn", "Phần trăm");
            yield return new DesignField("StackGroup", "Nhóm", () => column.StackGroup, v => column.StackGroup = v);
        }

        if (series is LineSeries line)
        {
            yield return Choice("LineType", "Kiểu đường", () => line.LineType, v => line.LineType = v,
                "Thẳng", "Cong", "Bậc giữa", "Bậc đầu", "Bậc cuối");
            yield return Number("Tension", "Độ căng (0–1)", () => line.Tension, v => line.Tension = v);
            yield return Number("StrokeWidth", "Độ dày nét", () => line.StrokeWidth, v => line.StrokeWidth = v);
            yield return Choice("DashStyle", "Kiểu nét", () => line.DashStyle, v => line.DashStyle = v,
                "Liền", "Gạch", "Chấm", "Gạch chấm", "Gạch hai chấm");
            yield return Choice("MarkerType", "Dạng điểm", () => line.MarkerType, v => line.MarkerType = v,
                "Tròn", "Vuông", "Thoi", "Tam giác", "Dấu nhân", "Dấu cộng");
            yield return Number("MarkerSize", "Cỡ điểm", () => line.MarkerSize, v => line.MarkerSize = v);
            yield return Toggle("ShowMarkers", "Hiện điểm", () => line.ShowMarkers, v => line.ShowMarkers = v);
        }

        if (series is AreaSeries area)
        {
            yield return Choice("Stacking", "Xếp chồng", () => area.Stacking, v => area.Stacking = v,
                "Không", "Cộng dồn", "Phần trăm");
            yield return Opacity(() => area.FillOpacity, v => area.FillOpacity = v);
        }

        if (series is ScatterSeries scatter)
        {
            yield return Number("Radius", "Bán kính", () => scatter.Radius, v => scatter.Radius = v);
        }

        if (series is RadarSeries radar)
        {
            yield return Choice("GridShape", "Lưới (chuỗi đầu)", () => radar.GridShape, v => radar.GridShape = v,
                "Đa giác", "Tròn");
            yield return Choice("MarkerType", "Dạng điểm", () => radar.MarkerType, v => radar.MarkerType = v,
                "Tròn", "Vuông", "Thoi", "Tam giác", "Dấu nhân", "Dấu cộng");
            yield return Toggle("ShowMarkers", "Hiện điểm", () => radar.ShowMarkers, v => radar.ShowMarkers = v);
            yield return Number("StrokeWidth", "Độ dày nét", () => radar.StrokeWidth, v => radar.StrokeWidth = v);
            yield return Opacity(() => radar.FillOpacity, v => radar.FillOpacity = v);
        }

        if (series is WaterfallSeries waterfall)
        {
            yield return Number("WidthRatio", "Độ rộng (0–1)", () => waterfall.WidthRatio, v => waterfall.WidthRatio = v);
            yield return Toggle("ShowConnectors", "Đường nối", () => waterfall.ShowConnectors, v => waterfall.ShowConnectors = v);
            yield return Toggle("ShowValues", "Hiện giá trị", () => waterfall.ShowValues, v => waterfall.ShowValues = v);
        }

        if (series is CandlestickSeries candle)
        {
            yield return Choice("DisplayMode", "Kiểu hiển thị", () => candle.DisplayMode, v => candle.DisplayMode = v,
                "Nến", "OHLC");
            yield return Color("FallingColor", "Màu giảm", () => candle.FallingColor,
                v => candle.FallingColor = v ?? throw new FormatException());
            yield return Number("WidthRatio", "Độ rộng (0–1)", () => candle.WidthRatio, v => candle.WidthRatio = v);
        }

        if (series is CircularSeries pie)
        {
            yield return Number("StartAngle", "Góc bắt đầu (°)", () => pie.StartAngle, v => pie.StartAngle = v);
            yield return Toggle("ShowLabels", "Hiện nhãn", () => pie.ShowLabels, v => pie.ShowLabels = v);
            yield return new DesignField("Colors", "Bảng màu (#RRGGBB, #RRGGBB)",
                () => string.Join(",", pie.Colors.Select(Hex)),
                v => pie.Colors = v == "" ? Array.Empty<int>() : v.Split(',').Select(c => ParseColor(c.Trim())).ToArray());

            if (pie is GaugeSeries gauge)
            {
                yield return Number("Maximum", "Giá trị tối đa", () => gauge.Maximum, v => gauge.Maximum = v);
                yield return Number("SweepAngle", "Góc quét (°)", () => gauge.SweepAngle, v => gauge.SweepAngle = v);
                yield return Number("CornerRadius", "Bo góc", () => gauge.CornerRadius, v => gauge.CornerRadius = v);
                yield return Color("TrackColor", "Màu nền cung", () => gauge.TrackColor, v => gauge.TrackColor = v);
            }
            else
            {
                yield return Number("SweepAngle", "Góc quét (°)", () => pie.SweepAngle, v => pie.SweepAngle = v);
                yield return Choice("HoverMode", "Hiệu ứng rê chuột", () => pie.HoverMode, v => pie.HoverMode = v,
                    "Đẩy lát", "Tô viền", "Không");
                yield return Number("PushOutDistance", "Khoảng đẩy lát", () => pie.PushOutDistance, v => pie.PushOutDistance = v);
                yield return Number("SeparatorWidth", "Độ rộng đường phân cách", () => pie.SeparatorWidth, v => pie.SeparatorWidth = v);
                yield return Color("SeparatorColor", "Màu đường phân cách", () => pie.SeparatorColor, v => pie.SeparatorColor = v);
                yield return Number("ExplodeDistance", "Khoảng tách lát", () => pie.ExplodeDistance, v => pie.ExplodeDistance = v);
                yield return Number("CornerRadius", "Bo góc", () => pie.CornerRadius, v => pie.CornerRadius = v);
                yield return Choice("LabelPosition", "Vị trí nhãn", () => pie.LabelPosition, v => pie.LabelPosition = v,
                    "Bên trong", "Bên ngoài");
                yield return Toggle("ShowLeaderLines", "Đường nối", () => pie.ShowLeaderLines, v => pie.ShowLeaderLines = v);
            }

            if (pie is DoughnutSeries ring)
            {
                yield return Number("HoleRatio", "Tỷ lệ lỗ (0–1)", () => ring.HoleRatio, v => ring.HoleRatio = v);
            }
        }
    }

    private static DesignField Opacity(Func<byte> get, Action<byte> set)
        => new("FillOpacity", "Độ đậm vùng tô (0–255)", () => XmlConvert.ToString(get()), v => set(XmlConvert.ToByte(v)));
}
