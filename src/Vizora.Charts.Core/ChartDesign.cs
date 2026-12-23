using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Vizora.Charts;

internal sealed class ChartDesign
{
    private readonly ChartModel source;
    internal ChartModel Preview
    {
        get; private set;
    }
    internal bool IncludeData
    {
        get; set;
    }
    internal string? Result
    {
        get; private set;
    }
    private readonly HashSet<DesignField> invalid = new();

    internal ChartDesign(ChartModel model)
    {
        source = model;
        Preview = ChartXml.Read(ChartXml.Serialize(model, false), model, out _);
    }

    internal sealed class Page
    {
        internal string Name
        {
            get;
        }
        internal string Icon
        {
            get;
        }
        internal int Index
        {
            get;
        }
        internal AxisGuide? Guide
        {
            get; set;
        }
        internal DesignField[] Fields
        {
            get;
        }

        internal Page(string name, string icon, IEnumerable<DesignField> fields, int index = -1)
        {
            Name = name;
            Icon = icon;
            Index = index;
            Fields = fields.ToArray();
        }

        internal string? Group(string key) => key switch
        {
            "Title" => "Nội dung",
            "SharedTooltip" => "Tương tác",
            "NumberFormat" => "Định dạng và đơn vị",
            "ColorThreshold" => "Màu theo điều kiện",
            "DataLabelVisible" => "Nhãn dữ liệu",
            "ShowGrid" => "Lưới",
            "Theme" => "Giao diện",
            "Visible" => "Bố cục",
            "FontFamily" => "Kiểu chữ",
            "Name" => "Thông tin chuỗi",
            "XMember" => "Nguồn dữ liệu",
            "PivotMember" => "Pivot",
            "Layout" => "Bố cục và tương tác",
            "Color" or "Colors" or "LowColor" => "Màu sắc",
            "Axis" => "Trục và hiển thị",
            "LineType" => "Đường",
            "MarkerType" => "Điểm dữ liệu",
            "Stacking" when Fields.Any(f => f.Key == "LineType") => "Vùng",
            "StartAngle" => "Hình dạng",
            "Shape" => "Hình dạng",
            "WidthRatio" when Fields.Any(f => f.Key == "BorderWidth") => "Cột và thanh",
            "ShowLabels" => "Hiển thị",
            "ShowMarkers" when !Fields.Any(f => f.Key == "MarkerType") => "Đường và điểm",
            "Minimum" => "Thang đo",
            "Maximum" when !Fields.Any(f => f.Key == "Minimum") => "Thang đo",
            "NodeWidth" => "Nút và dải luồng",
            "CellGap" or "TileGap" => "Hình dạng ô",
            _ => null
        };
    }

    internal string Text(string caption) => source.Localization.DesignerText(caption);

    internal string Heading(Page page) => page.Index < 0
        ? Text(page.Name)
        : source.Localization.Format(ChartTextKey.DesignerHeading, page.Index + 1, Text(page.Name));

    internal string Summary => source.Localization.Format(ChartTextKey.DesignerSummary,
        Preview.Series.Count, Preview.Series.Sum(s => (long)s.Items.Count));

    internal string SeriesName(int index)
    {
        var name = Preview.Series[index].Name;
        return string.IsNullOrWhiteSpace(name) ? source.Localization.Format(ChartTextKey.DesignerSeries, index + 1) : name;
    }

    internal string SeriesType(int index)
    {
        var name = Preview.Series[index].GetType().Name;
        return name.EndsWith("Series", StringComparison.Ordinal) ? name.Substring(0, name.Length - 6) : name;
    }

    internal int SeriesColor(int index)
    {
        var series = Preview.Series[index];
        if (series is TreeMapSeries tree)
        {
            return tree.GroupColor(0, Preview.Theme);
        }

        if (series is HeatMapSeries heat)
        {
            return heat.HighColor;
        }

        if (series is FunnelSeries funnel)
        {
            return funnel.StageColor(0, Preview.Theme);
        }

        if (series is SankeySeries flow)
        {
            return flow.NodeColor(0, Preview.Theme);
        }

        if (series is CircularSeries pie && pie.Items.Count > 0)
        {
            return pie.GetSliceColor(0, pie.Items[0]);
        }

        var colors = Preview.Theme.Palette;
        return series is CandlestickSeries candle ? candle.RisingColor : series.Color ?? colors[index % colors.Count];
    }

    internal IEnumerable<Page> Sections()
    {
        var general = DesignField.General(Preview).ToList();
        var theme = Preview.Theme;
        var names = new List<string> { "Sáng", "Tối" };
        if (theme != ChartTheme.Light && theme != ChartTheme.Dark)
        {
            names.Add("Tùy chỉnh");
        }

        general.Add(new DesignField("Theme", "Giao diện",
            () => Preview.Theme == ChartTheme.Light ? names[0] : Preview.Theme == ChartTheme.Dark ? names[1] : names[2],
            v => Preview.Theme = v == names[0] ? ChartTheme.Light : v == names[1] ? ChartTheme.Dark : theme,
            names.ToArray(), names.ToArray()));
        yield return new Page("Tổng quan", "\uE80F", general);
        yield return new Page("Chú thích", "\uE8FD", DesignField.Legend(Preview.Legend));

        for (var i = 0; i < Preview.Series.Count; i++)
        {
            var series = Preview.Series[i];
            var fields = DesignField.Series(series).ToList();
            if (source.DataSource == null || series.PointSelector != null)
            {
                fields.RemoveAll(f => f.Key is "XMember" or "YMember" or "LowMember"
                    or "PivotMember" or "PivotAggregation" or "PivotMissingAsZero");
            }
            if (series is IRangeSeries)
            {
                if (series.Items.Any(p => p.IsRange))
                {
                    fields.RemoveAll(f => f.Key is "Stacking" or "StackGroup");
                }
                else
                {
                    fields.RemoveAll(f => f.Key == "RangeLabels");
                }
            }

            if (series is CircularSeries or SankeySeries or HeatMapSeries or TreeMapSeries or FunnelSeries)
            {
                var labels = fields.Where(f => f.Key is "LabelPosition" or "ShowLabels" or
                    "ShowLeaderLines" or "ShowValues" or "ShowPercentages" or "ShowGroupLabels").ToList();
                var name = Preview.Series.Count == 1 ? "Nhãn dữ liệu" : source.Localization.Format(ChartTextKey.DesignerLabels, i + 1);
                yield return new Page(name, "\uE8EC", labels);
                fields.RemoveAll(f => labels.Contains(f) || (series is not HeatMapSeries && f.Key == "Color"));
                if (series is HeatMapSeries)
                {
                    var scale = fields.Where(f => f.Key is "Minimum" or "Maximum" or
                        "LowColor" or "MiddleColor" or "HighColor").ToArray();
                    yield return new Page("Thang màu", "\uE790", scale);
                    fields.RemoveAll(f => scale.Contains(f));
                }
            }

            yield return new Page(SeriesType(i), "", fields, i);
        }

        if (Preview.Series.Any(s => s is ColumnSeries or LineSeries or ScatterSeries or CandlestickSeries or WaterfallSeries))
        {
            foreach (var axis in ChartXml.Axes(Preview))
            {
                yield return new Page("Trục " + axis.Key.Substring(4), "\uE9D9", ChartXml.AxisFields(axis.Key, axis.Value));
            }
            for (var i = 0; i < Preview.ConstantLines.Count; i++)
            {
                yield return new Page(source.Localization.Format(ChartTextKey.DesignerLine, i + 1), "\uE738", DesignField.Guide(Preview.ConstantLines[i]))
                {
                    Guide = Preview.ConstantLines[i]
                };
            }
            for (var i = 0; i < Preview.StripLines.Count; i++)
            {
                yield return new Page(source.Localization.Format(ChartTextKey.DesignerBand, i + 1), "\uE91B", DesignField.Guide(Preview.StripLines[i]))
                {
                    Guide = Preview.StripLines[i]
                };
            }
        }
    }

    internal IEnumerable<(string Text, Func<int> Run)> GuideActions(Page page)
    {
        if (page.Guide != null)
        {
            yield return ("Xóa mốc này", () =>
            {
                if (page.Guide is ConstantLine line)
                {
                    Preview.ConstantLines.Remove(line);
                }
                else if (page.Guide is StripLine strip)
                {
                    Preview.StripLines.Remove(strip);
                }
                return 0;
            }
            );
        }
        if (page.Name == "Tổng quan" && Sections().Any(p => p.Name == "Trục X"))
        {
            yield return ("+ Đường mốc", () =>
            {
                var line = new ConstantLine { Text = Text("Trung bình {value}"), Statistic = LineStatistic.Average };
                Preview.ConstantLines.Add(line);
                return Sections().TakeWhile(p => p.Guide != line).Count();
            }
            );
            yield return ("+ Dải giá trị", () =>
            {
                var peak = Preview.DisplaySeries.SelectMany(s => s.Items).Select(p => p.Y ?? 0).DefaultIfEmpty(1).Max();
                var strip = new StripLine { Start = peak * .6, End = peak * .9, Color = 0x129879 };
                Preview.StripLines.Add(strip);
                return Sections().TakeWhile(p => p.Guide != strip).Count();
            }
            );
        }
    }

    internal bool CanNavigate => invalid.Count == 0;

    internal bool Edit(DesignField field, string value)
    {
        try
        {
            field.Set(value);
            invalid.Remove(field);
            return true;
        }
        catch (FormatException)
        {
            invalid.Add(field);
            return false;
        }
    }

    internal string Export()
    {
        if (invalid.Count != 0)
        {
            throw new FormatException(source.Localization.Format(ChartTextKey.DesignerCheck, Text(invalid.First().Label)));
        }

        return ChartXml.Serialize(Preview, IncludeData);
    }

    internal void Import(string xml)
    {
        Preview = ChartXml.Read(xml, source, out var data);
        IncludeData = data;
        invalid.Clear();
    }

    internal void Apply()
    {
        if (Preview.DataBindingError != null)
        {
            throw new FormatException(Preview.DataBindingError);
        }
        foreach (var series in Preview.Series)
        {
            if (series is HeatMapSeries heat && heat.Minimum >= heat.Maximum)
            {
                throw new FormatException(Text("Cận dưới của Heatmap phải nhỏ hơn cận trên."));
            }

            var limit = series switch
            {
                GaugeSeries gauge => gauge.Maximum,
                RadarSeries => Preview.RadarMaximum,
                _ => null
            };

            if (limit.HasValue && series.Items.Any(p => p.Y > limit))
            {
                throw new FormatException(Text("Giới hạn phải lớn hơn hoặc bằng giá trị lớn nhất trong dữ liệu."));
            }
        }

        var xml = Export();
        ChartXml.Apply(source, xml);
        Result = xml;
    }

    internal static bool IsInputError(Exception e)
        => e is FormatException or ArgumentException or XmlException or OverflowException;
}
