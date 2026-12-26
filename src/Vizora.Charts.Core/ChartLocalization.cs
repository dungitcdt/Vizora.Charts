using System;
using System.Collections.Generic;
using System.Globalization;

namespace Vizora.Charts;

/// <summary>Per-chart UI language and overrides. Data formatting uses the chart's number and date settings.</summary>
public sealed class ChartLocalization : ObservableObject
{
    private string language = "en";
    private readonly Dictionary<ChartTextKey, string> overrides = new();
    private readonly Dictionary<string, string> customText = new(StringComparer.Ordinal);

    /// <summary>Language tag. English is the default. Vietnamese tags select Vietnamese.</summary>
    public string Language
    {
        get => language;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Specify a language tag.", nameof(value));
            }

            if (language == value)
            {
                return;
            }

            language = value;
            RaiseChanged(nameof(Language));
        }
    }

    /// <summary>Gets the effective text or overrides a key for this chart in every language.</summary>
    public string this[ChartTextKey key]
    {
        get
        {
            if (overrides.TryGetValue(key, out var text))
            {
                return text;
            }

            if (key == ChartTextKey.TreeMapBack && overrides.TryGetValue(ChartTextKey.Back, out text))
            {
                return text;
            }

            if (Strings.TryGetValue(key, out var pair))
            {
                return Vietnamese ? pair.Vietnamese : pair.English;
            }

            throw new ArgumentOutOfRangeException(nameof(key));
        }
        set
        {
            if (!Strings.ContainsKey(key))
            {
                throw new ArgumentOutOfRangeException(nameof(key));
            }

            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            if (overrides.TryGetValue(key, out var old) && old == value)
            {
                return;
            }

            overrides[key] = value;
            RaiseChanged("Item[]");
        }
    }

    /// <summary>Restores the localized default for a key.</summary>
    public void Reset(ChartTextKey key)
    {
        if (overrides.Remove(key))
        {
            RaiseChanged("Item[]");
        }
    }

    /// <summary>Returns application-defined text, or the key itself when no text has been assigned.</summary>
    public string GetCustomText(string key)
    {
        return customText.TryGetValue(key, out var value) ? value : key;
    }

    /// <summary>Sets text for a custom component. Pass null to remove the entry.</summary>
    public void SetCustomText(string key, string? value)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Specify a custom text key.", nameof(key));
        }

        if (value == null)
        {
            if (!customText.Remove(key))
            {
                return;
            }
        }
        else
        {
            if (customText.TryGetValue(key, out var old) && old == value)
            {
                return;
            }

            customText[key] = value;
        }

        RaiseChanged("Item[]");
    }

    private bool Vietnamese => language.Equals("vi", StringComparison.OrdinalIgnoreCase)
        || language.StartsWith("vi-", StringComparison.OrdinalIgnoreCase);

    internal string Format(ChartTextKey key, params object[] args)
    {
        try
        {
            return string.Format(CultureInfo.CurrentCulture, this[key], args);
        }
        catch (FormatException)
        {
            // A malformed override must not interrupt painting.
            var pair = Strings[key];
            return string.Format(CultureInfo.CurrentCulture, Vietnamese ? pair.Vietnamese : pair.English, args);
        }
    }

    internal void CopyFrom(ChartLocalization source)
    {
        language = source.language;
        overrides.Clear();
        foreach (var item in source.overrides)
        {
            overrides.Add(item.Key, item.Value);
        }

        customText.Clear();
        foreach (var item in source.customText)
        {
            customText.Add(item.Key, item.Value);
        }
    }

    internal string DesignerText(string caption)
    {
        return DesignerCaptions.TryGetValue(caption, out var key) ? this[key] : caption;
    }

    private static readonly Dictionary<ChartTextKey, (string Vietnamese, string English)> Strings = new()
    {
        [ChartTextKey.CandlePrices] = ("Nến cần đủ giá mở, cao nhất, thấp nhất và đóng", "Candles require open, high, low and close prices"),
        [ChartTextKey.CandleTime] = ("Mỗi thời điểm chỉ có một nến trong một chuỗi", "Only one candle per time and series is allowed"),
        [ChartTextKey.TreeMapBack] = ("‹ Quay lại", "‹ Back"),
        [ChartTextKey.TreeMapSeries] = ("Treemap cần một chuỗi độc lập trên trục chính", "Treemap requires a single series on the primary axis"),
        [ChartTextKey.SankeySeries] = ("Sankey cần một chuỗi độc lập trên trục chính", "Sankey requires a single series on the primary axis"),
        [ChartTextKey.SankeyCanvas] = ("Sankey cần IPolygonCanvas", "Sankey requires IPolygonCanvas"),
        [ChartTextKey.InsufficientSpace] = ("Không đủ không gian hoặc tổng giá trị quá lớn", "Insufficient space or total too large"),
        [ChartTextKey.Incoming] = ("Vào {0}", "Incoming {0}"),
        [ChartTextKey.WaterfallCategories] = ("Waterfall cần các danh mục riêng biệt theo thứ tự phát sinh", "Waterfall requires distinct categories in chronological order"),
        [ChartTextKey.OpeningBalance] = ("Số dư đầu kỳ phải nằm ở vị trí đầu tiên", "The opening balance must come first"),
        [ChartTextKey.TotalOverflow] = ("Tổng vượt phạm vi hiển thị", "Total exceeds the display range"),
        [ChartTextKey.DuplicateX] = ("Trùng giá trị X trong chuỗi {0}", "Duplicate X value in series {0}"),
        [ChartTextKey.PivotOverflow] = ("Kết quả Pivot vượt phạm vi hiển thị.", "Pivot result exceeds the display range."),
        [ChartTextKey.PivotFields] = ("Pivot cần chuỗi có một trường giá trị, không dùng LowMember hoặc PointSelector.", "Pivot requires a single value field without LowMember or PointSelector."),
        [ChartTextKey.PivotMembers] = ("Pivot cần XMember và YMember.", "Pivot requires XMember and YMember."),
        [ChartTextKey.MissingValue] = ("Thiếu giá trị {0}.", "Missing value for {0}."),
        [ChartTextKey.XType] = ("Các mốc X phải cùng kiểu dữ liệu.", "X values must have the same data type."),
        [ChartTextKey.RowError] = ("Dòng {0} · {1}", "Row {0} · {1}"),
        [ChartTextKey.PivotLimit] = ("Pivot vượt 1 triệu ô. Hãy giảm số nhóm hoặc số mốc X.", "Pivot exceeds one million cells. Reduce the number of groups or X values."),
        [ChartTextKey.HeatMapSeries] = ("Heatmap cần một chuỗi độc lập trên trục chính", "Heatmap requires a single series on the primary axis"),
        [ChartTextKey.HeatMapNames] = ("Heatmap cần tên cột và hàng cho từng ô", "Each heatmap cell needs a column and row name"),
        [ChartTextKey.HeatMapDuplicate] = ("Heatmap có ô trùng hàng và cột", "Duplicate heatmap row and column pair"),
        [ChartTextKey.NoData] = ("Chưa có dữ liệu", "No data"),
        [ChartTextKey.Bounds] = ("Giới hạn dưới phải nhỏ hơn giới hạn trên", "The lower bound must be less than the upper bound"),
        [ChartTextKey.HeatMapSpace] = ("Không đủ không gian hiển thị Heatmap", "Not enough space for the heatmap"),
        [ChartTextKey.Value] = ("Giá trị", "Value"),
        [ChartTextKey.Category] = ("Danh mục", "Category"),
        [ChartTextKey.Share] = ("Tỷ lệ", "Share"),
        [ChartTextKey.MoreItems] = ("+ {0} mục khác", "+ {0} more"),
        [ChartTextKey.Total] = ("Tổng", "Total"),
        [ChartTextKey.FunnelSeries] = ("Funnel cần một chuỗi độc lập trên trục chính", "Funnel requires a single series on the primary axis"),
        [ChartTextKey.FunnelCanvas] = ("Funnel cần IPolygonCanvas", "Funnel requires IPolygonCanvas"),
        [ChartTextKey.FunnelStages] = ("Funnel cần tên giai đoạn riêng biệt và giá trị không âm", "Funnel requires unique stage names and nonnegative values"),
        [ChartTextKey.FunnelPositive] = ("Funnel cần ít nhất một giá trị dương", "Funnel requires at least one positive value"),
        [ChartTextKey.FunnelSpace] = ("Không đủ không gian để hiển thị phễu", "Not enough space for the funnel"),
        [ChartTextKey.Comparison] = ("{0} so với {1}", "{0} compared with {1}"),
        [ChartTextKey.NegativeValue] = ("{0} · Không chấp nhận giá trị âm", "{0} · Negative values are not allowed"),
        [ChartTextKey.GrandTotal] = ("Tổng cộng", "Grand total"),
        [ChartTextKey.RadarSeries] = ("Radar chỉ dùng các chuỗi Radar trên cùng một thang đo", "Radar requires radar series on a shared scale"),
        [ChartTextKey.RadarNames] = ("Mỗi tiêu chí Radar cần một tên riêng trong từng chuỗi", "Radar categories must be unique within each series"),
        [ChartTextKey.RadarNegative] = ("Radar không hỗ trợ giá trị âm", "Radar does not support negative values"),
        [ChartTextKey.RadarCount] = ("Radar cần ít nhất 3 tiêu chí", "Radar requires at least 3 categories"),
        [ChartTextKey.RadarLimit] = ("Giá trị vượt giới hạn Radar", "Value exceeds the radar limit"),
        [ChartTextKey.GaugeRange] = ("Giá trị Gauge phải nằm trong khoảng 0 đến {0}", "Gauge values must be between 0 and {0}"),
        [ChartTextKey.GaugeSpace] = ("Không đủ chỗ hiển thị các vòng Gauge", "Not enough space for gauge rings"),
        [ChartTextKey.SankeyFields] = ("Sankey cần nguồn, đích và giá trị của mỗi luồng", "Each Sankey link requires a source, target and value"),
        [ChartTextKey.SankeyOverflow] = ("Tổng giá trị Sankey quá lớn", "Sankey total is too large"),
        [ChartTextKey.NoFlow] = ("Chưa có luồng dữ liệu", "No flow data"),
        [ChartTextKey.SankeyCycle] = ("Sankey không hỗ trợ luồng có vòng lặp", "Sankey does not support cycles"),
        [ChartTextKey.BindingError] = ("Dòng {0} · {1} · {2}", "Row {0} · {1} · {2}"),
        [ChartTextKey.TreeMapFields] = ("Treemap cần tên và giá trị không âm cho mỗi ô", "Each treemap tile needs a name and a nonnegative value"),
        [ChartTextKey.TreeMapConflict] = ("Tên ô Treemap trùng tên nhóm", "Tile and group names must differ"),
        [ChartTextKey.TreeMapDuplicate] = ("Tên ô phải duy nhất trong mỗi nhóm Treemap", "Tile names must be unique within each group"),
        [ChartTextKey.TreeMapPositive] = ("Chưa có giá trị dương cho Treemap", "No positive treemap values"),
        [ChartTextKey.Back] = ("‹ Trở lại", "‹ Back"),
        [ChartTextKey.SecondaryAxis] = (" (phải)", " (right)"),
        [ChartTextKey.Increase] = ("Tăng", "Increase"),
        [ChartTextKey.Decrease] = ("Giảm", "Decrease"),
        [ChartTextKey.NoSeries] = ("Chưa có chuỗi hiển thị", "No visible series"),
        [ChartTextKey.RangeSeries] = ("Dữ liệu khoảng cần Area, Column hoặc Bar không xếp chồng", "Ranges require unstacked Area, Column or Bar series"),
        [ChartTextKey.PieSeries] = ("Pie và Doughnut chỉ dùng một chuỗi, không ghép với trục Cartesian", "Pie and Doughnut require one series without Cartesian axes"),
        [ChartTextKey.MixedX] = ("Cần cùng kiểu trục X", "X axes must have the same type"),
        [ChartTextKey.MixedOrientation] = ("Không thể ghép thanh ngang với biểu đồ đứng", "Horizontal bars cannot be combined with vertical charts"),
        [ChartTextKey.BarAxis] = ("Thanh ngang chỉ dùng trục chính", "Horizontal bars require the primary axis"),
        [ChartTextKey.MixedPercent] = ("Cần tách trục cho tỷ lệ 100% và giá trị thường", "Percentages and regular values require separate axes"),
        [ChartTextKey.LogPositive] = ("Trục logarit cần giá trị dương", "Logarithmic axes require positive values"),
        [ChartTextKey.OutOfRange] = ("Ngoài phạm vi hiển thị", "Outside the display range"),
        [ChartTextKey.EmptyRow] = ("Dòng dữ liệu trống.", "Empty data row."),
        [ChartTextKey.NumericField] = ("Trường '{0}' cần giá trị số.", "Field '{0}' requires a numeric value."),
        [ChartTextKey.FiniteValue] = ("Giá trị {0} phải là số hữu hạn.", "Value for {0} must be finite."),
        [ChartTextKey.MissingField] = ("Không tìm thấy trường '{0}'.", "Field '{0}' not found."),
        [ChartTextKey.Outgoing] = ("Ra {0}", "Outgoing {0}"),
        [ChartTextKey.Series] = ("Series {0}", "Series {0}"),
        [ChartTextKey.SeriesHeader] = ("Series", "Series"),
        [ChartTextKey.Size] = ("Size", "Size"),
        [ChartTextKey.Frequency] = ("Tần suất", "Frequency"),
        [ChartTextKey.Count] = ("Số lượng", "Count"),
        [ChartTextKey.Cumulative] = ("Tích lũy (%)", "Cumulative (%)"),
        [ChartTextKey.XmlSeriesType] = ("Chuỗi {0} cần kiểu {1}.", "Series {0} requires type {1}."),
        [ChartTextKey.XmlAttribute] = ("Thuộc tính không được hỗ trợ: {0}", "Unsupported attribute: {0}"),
        [ChartTextKey.XmlApply] = ("Dùng Apply trên biểu đồ đã có chuỗi {0}.", "Use Apply on a chart with a {0} series."),
        [ChartTextKey.XmlMissing] = ("Thiếu {0} trong {1}.", "Missing {0} in {1}."),
        [ChartTextKey.InvalidField] = ("Giá trị không hợp lệ cho {0}.", "Invalid value for {0}."),
        [ChartTextKey.Classic] = ("Cổ điển", "Classic"),
        [ChartTextKey.Ocean] = ("Đại dương", "Ocean"),
        [ChartTextKey.Sunset] = ("Hoàng hôn", "Sunset"),
        [ChartTextKey.DesignerDivisor] = ("Chia cho {0:N0}", "Divide by {0:N0}"),
        [ChartTextKey.DesignerSummary] = ("{0} chuỗi   ·   {1:N0} điểm", "{0} series   ·   {1:N0} points"),
        [ChartTextKey.DesignerSeries] = ("Chuỗi {0}", "Series {0}"),
        [ChartTextKey.DesignerLabels] = ("Nhãn chuỗi {0}", "Series {0} labels"),
        [ChartTextKey.DesignerLine] = ("Đường mốc {0}", "Reference line {0}"),
        [ChartTextKey.DesignerBand] = ("Dải giá trị {0}", "Range band {0}"),
        [ChartTextKey.DesignerHeading] = ("Chuỗi {0} · {1}", "Series {0} · {1}"),
        [ChartTextKey.DesignerCheck] = ("Kiểm tra lại {0}. Dùng dấu chấm cho số thập phân.", "Check {0}. Use a decimal point."),
        [ChartTextKey.CandleOpen] = ("O", "O"),
        [ChartTextKey.CandleHigh] = ("H", "H"),
        [ChartTextKey.CandleLow] = ("L", "L"),
        [ChartTextKey.CandleClose] = ("C", "C"),
        [ChartTextKey.Aurora] = ("Aurora", "Aurora"),
        [ChartTextKey.Lagoon] = ("Lagoon", "Lagoon"),
        [ChartTextKey.Terra] = ("Terra", "Terra"),
        [ChartTextKey.Sorbet] = ("Sorbet", "Sorbet"),
        [ChartTextKey.Nordic] = ("Nordic", "Nordic"),
        [ChartTextKey.Neon] = ("Neon", "Neon"),
        [ChartTextKey.XmlMissingChart] = ("Thiếu Chart.", "Missing Chart element."),
        [ChartTextKey.XmlInvalidVersion] = ("Cấu trúc hoặc phiên bản XML không hợp lệ.", "Invalid XML structure or version."),
        [ChartTextKey.XmlSeriesCount] = ("Số chuỗi dữ liệu không khớp với biểu đồ.", "Series count does not match the chart."),
        [ChartTextKey.XmlDataMismatch] = ("Dữ liệu không khớp với thuộc tính Data.", "Data does not match the Data attribute."),
        [ChartTextKey.XmlWaterfallRequired] = ("Mốc số dư cần thuộc chuỗi Waterfall.", "Balance points require a Waterfall series."),
        [ChartTextKey.XmlTreeMapRequired] = ("Dữ liệu phân cấp cần thuộc chuỗi Treemap.", "Hierarchical data requires a Treemap series."),
        [ChartTextKey.XmlHeatMapRequired] = ("Ô dữ liệu cần thuộc chuỗi HeatMap.", "Cell data requires a HeatMap series."),
        [ChartTextKey.XmlSankeyRequired] = ("Dữ liệu luồng phải thuộc chuỗi Sankey.", "Flow data requires a Sankey series."),
        [ChartTextKey.XmlRangeSeries] = ("Dữ liệu khoảng cần Area, Column hoặc Bar không xếp chồng.", "Ranges require unstacked Area, Column or Bar series."),
        [ChartTextKey.XmlPalette] = ("Bảng màu không đầy đủ.", "Incomplete palette."),
        [ChartTextKey.XmlPivotPoint] = ("Điểm Pivot không hợp lệ.", "Invalid pivot point."),
        [ChartTextKey.XmlWaterfallPoint] = ("Mốc Waterfall không hợp lệ.", "Invalid waterfall point."),
        [ChartTextKey.XmlPointAttribute] = ("Thuộc tính Point không hợp lệ.", "Invalid point attribute."),
        [ChartTextKey.XmlPoint] = ("Điểm dữ liệu không hợp lệ.", "Invalid data point."),
        [ChartTextKey.XmlRange] = ("Khoảng giá trị không hợp lệ.", "Invalid range."),
        [ChartTextKey.XmlCandlePrices] = ("Nến cần đủ bốn giá OHLC.", "Candles require all four OHLC prices."),
    };

    // Designer choices and XML values stay unchanged. Only their captions are localized.
    private static readonly Dictionary<string, ChartTextKey> DesignerCaptions = new(StringComparer.Ordinal);

    static ChartLocalization()
    {
        void Register(ChartTextKey key, string vietnamese, string english)
        {
            Strings.Add(key, (vietnamese, english));
            DesignerCaptions.Add(vietnamese, key);
        }

        Register(ChartTextKey.DesignerSharedTooltip, "Tooltip chung", "Shared tooltip");
        Register(ChartTextKey.DesignerContent, "Nội dung", "Content");
        Register(ChartTextKey.DesignerInteraction, "Tương tác", "Interaction");
        Register(ChartTextKey.DesignerFormatsAndUnits, "Định dạng và đơn vị", "Formats and units");
        Register(ChartTextKey.DesignerConditionalColors, "Màu theo điều kiện", "Conditional colors");
        Register(ChartTextKey.DesignerDataLabels, "Nhãn dữ liệu", "Data labels");
        Register(ChartTextKey.DesignerGrid, "Lưới", "Grid");
        Register(ChartTextKey.DesignerTheme, "Giao diện", "Theme");
        Register(ChartTextKey.DesignerLayout, "Bố cục", "Layout");
        Register(ChartTextKey.DesignerTypography, "Kiểu chữ", "Typography");
        Register(ChartTextKey.DesignerSeriesDetails, "Thông tin chuỗi", "Series details");
        Register(ChartTextKey.DesignerDataSource, "Nguồn dữ liệu", "Data source");
        Register(ChartTextKey.DesignerLayoutAndInteraction, "Bố cục và tương tác", "Layout and interaction");
        Register(ChartTextKey.DesignerColors, "Màu sắc", "Colors");
        Register(ChartTextKey.DesignerAxisAndDisplay, "Trục và hiển thị", "Axis and display");
        Register(ChartTextKey.DesignerLineSection, "Đường", "Line");
        Register(ChartTextKey.DesignerDataPoints, "Điểm dữ liệu", "Data points");
        Register(ChartTextKey.DesignerArea, "Vùng", "Area");
        Register(ChartTextKey.DesignerShape, "Hình dạng", "Shape");
        Register(ChartTextKey.DesignerColumnsAndBars, "Cột và thanh", "Columns and bars");
        Register(ChartTextKey.DesignerDisplay, "Hiển thị", "Display");
        Register(ChartTextKey.DesignerLineAndMarkers, "Đường và điểm", "Line and markers");
        Register(ChartTextKey.DesignerScale, "Thang đo", "Scale");
        Register(ChartTextKey.DesignerNodesAndLinks, "Nút và dải luồng", "Nodes and links");
        Register(ChartTextKey.DesignerCellShape, "Hình dạng ô", "Cell shape");
        Register(ChartTextKey.DesignerLight, "Sáng", "Light");
        Register(ChartTextKey.DesignerDark, "Tối", "Dark");
        Register(ChartTextKey.DesignerCustom, "Tùy chỉnh", "Custom");
        Register(ChartTextKey.DesignerOverview, "Tổng quan", "Overview");
        Register(ChartTextKey.DesignerLegend, "Chú thích", "Legend");
        Register(ChartTextKey.DesignerColorScale, "Thang màu", "Color scale");
        Register(ChartTextKey.DesignerAxisPrefix, "Trục ", "Axis ");
        Register(ChartTextKey.DesignerRemoveGuide, "Xóa mốc này", "Remove guide");
        Register(ChartTextKey.DesignerXAxis, "Trục X", "X axis");
        Register(ChartTextKey.DesignerAddReferenceLine, "+ Đường mốc", "+ Reference line");
        Register(ChartTextKey.DesignerAddRangeBand, "+ Dải giá trị", "+ Range band");
        Register(ChartTextKey.DesignerHeatMapBounds, "Cận dưới của Heatmap phải nhỏ hơn cận trên.", "The heatmap lower bound must be less than the upper bound.");
        Register(ChartTextKey.DesignerValueLimit, "Giới hạn phải lớn hơn hoặc bằng giá trị lớn nhất trong dữ liệu.", "The limit must be at least the largest data value.");
        Register(ChartTextKey.DesignerMissingModel, "Chưa có ChartModel.", "No ChartModel assigned.");
        Register(ChartTextKey.DesignerDataSeries, "Chuỗi dữ liệu", "Data series");
        Register(ChartTextKey.DesignerSettings, "Thiết lập", "Settings");
        Register(ChartTextKey.DesignerSeriesPalette, "Bảng màu chuỗi", "Series palette");
        Register(ChartTextKey.DesignerCheckFields, "Kiểm tra ô màu đỏ trước khi chuyển mục.", "Check the fields highlighted in red before switching sections.");
        Register(ChartTextKey.DesignerPreview, "Xem trước", "Preview");
        Register(ChartTextKey.DesignerShowValues, "Hiện giá trị", "Show values");
        Register(ChartTextKey.DesignerPosition, "Vị trí", "Position");
        Register(ChartTextKey.DesignerAutomatic, "Tự động", "Automatic");
        Register(ChartTextKey.DesignerCenter, "Giữa", "Center");
        Register(ChartTextKey.DesignerInsideBase, "Trong đầu", "Inside base");
        Register(ChartTextKey.DesignerInsideEnd, "Trong cuối", "Inside end");
        Register(ChartTextKey.DesignerOutsideEnd, "Ngoài cuối", "Outside end");
        Register(ChartTextKey.DesignerTop, "Trên", "Top");
        Register(ChartTextKey.DesignerBottom, "Dưới", "Bottom");
        Register(ChartTextKey.DesignerLeft, "Trái", "Left");
        Register(ChartTextKey.DesignerRight, "Phải", "Right");
        Register(ChartTextKey.DesignerNumberFormat, "Định dạng số", "Number format");
        Register(ChartTextKey.DesignerRotation, "Góc xoay", "Rotation");
        Register(ChartTextKey.DesignerPadding, "Khoảng đệm", "Padding");
        Register(ChartTextKey.DesignerCornerRadius, "Bo góc", "Corner radius");
        Register(ChartTextKey.DesignerAllowOverlappingLabels, "Cho phép chồng nhãn", "Allow overlapping labels");
        Register(ChartTextKey.DesignerText, "Chữ", "Text");
        Register(ChartTextKey.DesignerBackground, "Nền", "Background");
        Register(ChartTextKey.DesignerShowAxis, "Hiện trục", "Show axis");
        Register(ChartTextKey.DesignerTitle, "Tiêu đề", "Title");
        Register(ChartTextKey.DesignerReverseDirection, "Đảo chiều", "Reverse direction");
        Register(ChartTextKey.DesignerLabelInterval, "Bước nhãn", "Label interval");
        Register(ChartTextKey.DesignerAutoRotate, "Tự xoay", "Auto-rotate");
        Register(ChartTextKey.DesignerWrapText, "Xuống dòng", "Wrap text");
        Register(ChartTextKey.DesignerMinimum, "Thấp nhất", "Minimum");
        Register(ChartTextKey.DesignerMaximum, "Cao nhất", "Maximum");
        Register(ChartTextKey.DesignerTickInterval, "Bước chia", "Tick interval");
        Register(ChartTextKey.DesignerUnit, "Đơn vị", "Unit");
        Register(ChartTextKey.DesignerUseChartSetting, "Theo biểu đồ", "Use chart setting");
        Register(ChartTextKey.DesignerGridlines, "Đường lưới", "Gridlines");
        Register(ChartTextKey.DesignerThickness, "Độ dày", "Thickness");
        Register(ChartTextKey.DesignerStrokeStyle, "Kiểu nét", "Stroke style");
        Register(ChartTextKey.DesignerSolid, "Liền", "Solid");
        Register(ChartTextKey.DesignerDashed, "Đứt", "Dashed");
        Register(ChartTextKey.DesignerDotted, "Chấm", "Dotted");
        Register(ChartTextKey.DesignerLabel, "Nhãn", "Label");
        Register(ChartTextKey.DesignerAxis, "Trục", "Axis");
        Register(ChartTextKey.DesignerColor, "Màu", "Color");
        Register(ChartTextKey.DesignerValue, "Giá trị", "Value");
        Register(ChartTextKey.DesignerAverage, "Trung bình", "Average");
        Register(ChartTextKey.DesignerMedian, "Trung vị", "Median");
        Register(ChartTextKey.DesignerLevel, "Mức", "Level");
        Register(ChartTextKey.DesignerAlongXAxis, "Theo trục X", "Along X axis");
        Register(ChartTextKey.DesignerFrom, "Từ", "From");
        Register(ChartTextKey.DesignerTo, "Đến", "To");
        Register(ChartTextKey.DesignerOpacity, "Độ đậm (0–1)", "Opacity (0–1)");
        Register(ChartTextKey.DesignerTitleBar, "Thiết kế biểu đồ", "Chart designer");
        Register(ChartTextKey.DesignerXmlTitle, "Thiết kế XML", "XML designer");
        Register(ChartTextKey.DesignerCancel, "Hủy", "Cancel");
        Register(ChartTextKey.DesignerApply, "Áp dụng", "Apply");
        Register(ChartTextKey.DesignerCopy, "Sao chép", "Copy");
        Register(ChartTextKey.DesignerIncludeData, "Kèm dữ liệu", "Include data");
        Register(ChartTextKey.DesignerOn, "Bật", "On");
        Register(ChartTextKey.DesignerOff, "Tắt", "Off");
        Register(ChartTextKey.DesignerColorFormat, "Dùng màu #RRGGBB.", "Use #RRGGBB colors.");
        Register(ChartTextKey.DesignerXAxisCharacters, "Ký tự trục X (0 = tự động)", "X-axis characters (0 = auto)");
        Register(ChartTextKey.DesignerPixelSnapping, "Căn theo pixel", "Pixel snapping");
        Register(ChartTextKey.DesignerAlwaysOn, "Luôn bật", "Always on");
        Register(ChartTextKey.DesignerCrosshair, "Đường dóng", "Crosshair");
        Register(ChartTextKey.DesignerDataTable, "Bảng dữ liệu", "Data table");
        Register(ChartTextKey.DesignerHideZeroValues, "Ẩn giá trị bằng 0", "Hide zero values");
        Register(ChartTextKey.DesignerDateFormat, "Định dạng ngày", "Date format");
        Register(ChartTextKey.DesignerScaledNumberFormat, "Định dạng số sau khi chia", "Scaled number format");
        Register(ChartTextKey.DesignerScaledColumns, "Cột được chia (* = tất cả)", "Scaled columns (* = all)");
        Register(ChartTextKey.DesignerUnscaled, "Giữ nguyên", "Unscaled");
        Register(ChartTextKey.DesignerDisplayUnit, "Đơn vị hiển thị", "Display unit");
        Register(ChartTextKey.DesignerSecondaryAxisUnit, "Đơn vị trục phụ", "Secondary axis unit");
        Register(ChartTextKey.DesignerRadarLimit, "Giới hạn Radar", "Radar limit");
        Register(ChartTextKey.DesignerClickToToggleSeries, "Bấm để ẩn/hiện chuỗi", "Click to toggle series");
        Register(ChartTextKey.DesignerShowLegend, "Hiện chú thích", "Show legend");
        Register(ChartTextKey.DesignerFont, "Phông chữ", "Font");
        Register(ChartTextKey.DesignerFontSize, "Cỡ chữ (0 = tự động)", "Font size (0 = auto)");
        Register(ChartTextKey.DesignerBold, "Đậm", "Bold");
        Register(ChartTextKey.DesignerItalic, "Nghiêng", "Italic");
        Register(ChartTextKey.DesignerTextColor, "Màu chữ", "Text color");
        Register(ChartTextKey.DesignerSeriesName, "Tên chuỗi", "Series name");
        Register(ChartTextKey.DesignerXAxisField, "Trường trục X", "X-axis field");
        Register(ChartTextKey.DesignerValueField, "Trường giá trị", "Value field");
        Register(ChartTextKey.DesignerThreshold, "Ngưỡng", "Threshold");
        Register(ChartTextKey.DesignerBelowThreshold, "Dưới ngưỡng", "Below threshold");
        Register(ChartTextKey.DesignerAtOrAboveThreshold, "Từ ngưỡng", "At or above threshold");
        Register(ChartTextKey.DesignerGroupField, "Trường nhóm", "Group field");
        Register(ChartTextKey.DesignerAggregation, "Tổng hợp", "Aggregation");
        Register(ChartTextKey.DesignerTotal, "Tổng", "Total");
        Register(ChartTextKey.DesignerMinimumAggregation, "Nhỏ nhất", "Minimum");
        Register(ChartTextKey.DesignerMaximumAggregation, "Lớn nhất", "Maximum");
        Register(ChartTextKey.DesignerCount, "Đếm", "Count");
        Register(ChartTextKey.DesignerTreatBlanksAsZero, "Ô trống bằng 0", "Treat blanks as zero");
        Register(ChartTextKey.DesignerLowerBoundField, "Trường cận dưới", "Lower bound field");
        Register(ChartTextKey.DesignerLowColor, "Màu thấp", "Low color");
        Register(ChartTextKey.DesignerMiddleColor, "Màu giữa", "Middle color");
        Register(ChartTextKey.DesignerHighColor, "Màu cao", "High color");
        Register(ChartTextKey.DesignerLowerBound, "Cận dưới (trống = tự động)", "Lower bound (blank = auto)");
        Register(ChartTextKey.DesignerUpperBound, "Cận trên (trống = tự động)", "Upper bound (blank = auto)");
        Register(ChartTextKey.DesignerCellGap, "Khoảng cách ô", "Cell gap");
        Register(ChartTextKey.DesignerIncreaseColor, "Màu tăng", "Increase color");
        Register(ChartTextKey.DesignerTotalColor, "Màu tổng", "Total color");
        Register(ChartTextKey.DesignerLayoutType, "Kiểu bố cục", "Layout type");
        Register(ChartTextKey.DesignerEnableDrilldown, "Đi sâu vào nhóm (drilldown)", "Enable drilldown");
        Register(ChartTextKey.DesignerPalette, "Bảng màu (#RRGGBB, #RRGGBB)", "Palette (#RRGGBB, #RRGGBB)");
        Register(ChartTextKey.DesignerTileNames, "Tên ô", "Tile names");
        Register(ChartTextKey.DesignerGroupNames, "Tên nhóm", "Group names");
        Register(ChartTextKey.DesignerShareOfTotal, "Tỷ trọng trong tổng", "Share of total");
        Register(ChartTextKey.DesignerFunnel, "Phễu", "Funnel");
        Register(ChartTextKey.DesignerPyramid, "Kim tự tháp", "Pyramid");
        Register(ChartTextKey.DesignerNeckWidth, "Rộng cổ phễu (0–1)", "Neck width (0–1)");
        Register(ChartTextKey.DesignerNeckHeight, "Cao cổ phễu (0–<1)", "Neck height (0–<1)");
        Register(ChartTextKey.DesignerStageGap, "Khoảng cách tầng", "Stage gap");
        Register(ChartTextKey.DesignerStageNames, "Tên giai đoạn", "Stage names");
        Register(ChartTextKey.DesignerRatioToPreviousStage, "Tỷ lệ so với bước trước", "Ratio to previous stage");
        Register(ChartTextKey.DesignerNodeWidth, "Độ rộng nút", "Node width");
        Register(ChartTextKey.DesignerNodeGap, "Khoảng cách nút", "Node gap");
        Register(ChartTextKey.DesignerLinkOpacity, "Độ đậm dải (0–255)", "Link opacity (0–255)");
        Register(ChartTextKey.DesignerNodeNames, "Tên nút", "Node names");
        Register(ChartTextKey.DesignerDecreaseColor, "Màu giảm", "Decrease color");
        Register(ChartTextKey.DesignerYAxis, "Trục Y", "Y axis");
        Register(ChartTextKey.DesignerPrimary, "Chính", "Primary");
        Register(ChartTextKey.DesignerSecondary, "Phụ", "Secondary");
        Register(ChartTextKey.DesignerBulletTarget, "Mục tiêu Bullet", "Bullet target");
        Register(ChartTextKey.DesignerRangeLabels, "Nhãn khoảng", "Range labels");
        Register(ChartTextKey.DesignerHidden, "Ẩn", "Hidden");
        Register(ChartTextKey.DesignerEndpoints, "Hai đầu", "Endpoints");
        Register(ChartTextKey.DesignerDifference, "Độ chênh", "Difference");
        Register(ChartTextKey.DesignerFillGroup, "Lấp đầy nhóm", "Fill group");
        Register(ChartTextKey.DesignerWidth, "Độ rộng (0–1)", "Width (0–1)");
        Register(ChartTextKey.DesignerBorderColor, "Màu viền", "Border color");
        Register(ChartTextKey.DesignerBorderWidth, "Độ dày viền", "Border width");
        Register(ChartTextKey.DesignerStacking, "Xếp chồng", "Stacking");
        Register(ChartTextKey.DesignerNone, "Không", "None");
        Register(ChartTextKey.DesignerStacked, "Cộng dồn", "Stacked");
        Register(ChartTextKey.DesignerPercent, "Phần trăm", "Percent");
        Register(ChartTextKey.DesignerGroup, "Nhóm", "Group");
        Register(ChartTextKey.DesignerLineType, "Kiểu đường", "Line type");
        Register(ChartTextKey.DesignerStraight, "Thẳng", "Straight");
        Register(ChartTextKey.DesignerStepCenter, "Bậc giữa", "Step center");
        Register(ChartTextKey.DesignerStepStart, "Bậc đầu", "Step start");
        Register(ChartTextKey.DesignerStepEnd, "Bậc cuối", "Step end");
        Register(ChartTextKey.DesignerTension, "Độ căng (0–1)", "Tension (0–1)");
        Register(ChartTextKey.DesignerStrokeWidth, "Độ dày nét", "Stroke width");
        Register(ChartTextKey.DesignerDash, "Gạch", "Dash");
        Register(ChartTextKey.DesignerDashDot, "Gạch chấm", "Dash dot");
        Register(ChartTextKey.DesignerDashDotDot, "Gạch hai chấm", "Dash dot dot");
        Register(ChartTextKey.DesignerMarkerShape, "Dạng điểm", "Marker shape");
        Register(ChartTextKey.DesignerCircle, "Tròn", "Circle");
        Register(ChartTextKey.DesignerSquare, "Vuông", "Square");
        Register(ChartTextKey.DesignerTriangle, "Tam giác", "Triangle");
        Register(ChartTextKey.DesignerCross, "Dấu nhân", "Cross");
        Register(ChartTextKey.DesignerPlus, "Dấu cộng", "Plus");
        Register(ChartTextKey.DesignerMarkerSize, "Cỡ điểm", "Marker size");
        Register(ChartTextKey.DesignerShowMarkers, "Hiện điểm", "Show markers");
        Register(ChartTextKey.DesignerRadius, "Bán kính", "Radius");
        Register(ChartTextKey.DesignerRadarGrid, "Lưới (chuỗi đầu)", "Grid (first series)");
        Register(ChartTextKey.DesignerPolygon, "Đa giác", "Polygon");
        Register(ChartTextKey.DesignerConnector, "Đường nối", "Connector");
        Register(ChartTextKey.DesignerDisplayStyle, "Kiểu hiển thị", "Display style");
        Register(ChartTextKey.DesignerCandles, "Nến", "Candles");
        Register(ChartTextKey.DesignerStartAngle, "Góc bắt đầu (°)", "Start angle (°)");
        Register(ChartTextKey.DesignerShowLabels, "Hiện nhãn", "Show labels");
        Register(ChartTextKey.DesignerMaximumValue, "Giá trị tối đa", "Maximum value");
        Register(ChartTextKey.DesignerSweepAngle, "Góc quét (°)", "Sweep angle (°)");
        Register(ChartTextKey.DesignerTrackColor, "Màu nền cung", "Track color");
        Register(ChartTextKey.DesignerPieHoverMode, "Hiệu ứng rê chuột", "Hover effect");
        Register(ChartTextKey.DesignerPushOutDistance, "Khoảng đẩy lát", "Push-out distance");
        Register(ChartTextKey.DesignerPushOut, "Đẩy lát", "Push out");
        Register(ChartTextKey.DesignerOutline, "Tô viền", "Outline");
        Register(ChartTextKey.DesignerSeparatorWidth, "Độ rộng đường phân cách", "Separator width");
        Register(ChartTextKey.DesignerSeparatorColor, "Màu đường phân cách", "Separator color");
        Register(ChartTextKey.DesignerSliceOffset, "Khoảng tách lát", "Slice offset");
        Register(ChartTextKey.DesignerLabelPosition, "Vị trí nhãn", "Label position");
        Register(ChartTextKey.DesignerInside, "Bên trong", "Inside");
        Register(ChartTextKey.DesignerOutside, "Bên ngoài", "Outside");
        Register(ChartTextKey.DesignerHoleRatio, "Tỷ lệ lỗ (0–1)", "Hole ratio (0–1)");
        Register(ChartTextKey.DesignerFillOpacity, "Độ đậm vùng tô (0–255)", "Fill opacity (0–255)");
        Register(ChartTextKey.DesignerY2Axis, "Trục Y2", "Y2 axis");
        Register(ChartTextKey.DesignerY3Axis, "Trục Y3", "Y3 axis");
        Register(ChartTextKey.DesignerY4Axis, "Trục Y4", "Y4 axis");
        Register(ChartTextKey.DesignerAverageTemplate, "Trung bình {value}", "Average {value}");
    }
}
