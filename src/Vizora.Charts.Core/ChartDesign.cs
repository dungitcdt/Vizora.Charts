using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Vizora.Charts;

internal sealed class ChartDesign
{
    private readonly ChartModel source;
    internal ChartModel Preview { get; private set; }
    internal bool IncludeData { get; set; }
    internal string? Result { get; private set; }
    private readonly HashSet<DesignField> invalid = new();

    internal ChartDesign(ChartModel model)
    {
        source = model;
        Preview = ChartXml.Read(ChartXml.Serialize(model, false), model, out _);
    }

    internal sealed class Page
    {
        internal string Name { get; }
        internal string Icon { get; }
        internal int Index { get; }
        internal DesignField[] Fields { get; }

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
            "Theme" => "Giao diện",
            "Visible" => "Bố cục",
            "FontFamily" => "Kiểu chữ",
            "Name" => "Thông tin chuỗi",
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

    internal static readonly (string Name, int[] Colors)[] Palettes =
    {
        ("Cổ điển", new[] { 0x3464da, 0x009681, 0xe57936, 0x834ec1, 0xc6476a, 0x4284ad }),
        ("Đại dương", new[] { 0x075985, 0x0d9488, 0x38bdf8, 0x4338ca, 0x2dd4bf, 0x0284c7 }),
        ("Hoàng hôn", new[] { 0xe05b40, 0x8b5cf6, 0xf59e0b, 0xdb2777, 0xf97316, 0x6b4195 })
    };

    internal string Summary => $"{Preview.Series.Count} chuỗi   ·   {Preview.Series.Sum(s => (long)s.Items.Count):N0} điểm";

    internal string SeriesName(int index)
    {
        var name = Preview.Series[index].Name;
        return string.IsNullOrWhiteSpace(name) ? $"Chuỗi {index + 1}" : name;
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

    internal void UsePalette(int[] colors)
    {
        Preview.BeginUpdate();
        try
        {
            for (int i = 0; i < Preview.Series.Count; i++)
            {
                var series = Preview.Series[i];
                if (series is HeatMapSeries heat)
                {
                    heat.LowColor = HeatMapSeries.Blend(0xffffff, colors[0], .12);
                    heat.MiddleColor = colors[1];
                    heat.HighColor = HeatMapSeries.Blend(colors[0], 0x000000, .3);
                }
                else if (series is TreeMapSeries tree)
                {
                    tree.Color = null;
                    tree.Colors = colors.ToArray();
                }
                else if (series is FunnelSeries funnel)
                {
                    funnel.Color = null;
                    funnel.Colors = colors.ToArray();
                }
                else if (series is SankeySeries flow)
                {
                    flow.Color = null;
                    flow.Colors = colors.ToArray();
                }
                else if (series is CircularSeries pie)
                {
                    pie.Colors = colors.ToArray();
                }
                else
                {
                    series.Color = colors[i % colors.Length];
                    if (series is CandlestickSeries candle)
                    {
                        candle.FallingColor = colors[(i + 1) % colors.Length];
                    }
                    else if (series is WaterfallSeries waterfall)
                    {
                        waterfall.IncreaseColor = colors[(i + 1) % colors.Length];
                        waterfall.DecreaseColor = colors[(i + 2) % colors.Length];
                    }
                }
            }
        }
        finally
        {
            Preview.EndUpdate();
        }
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

        for (int i = 0; i < Preview.Series.Count; i++)
        {
            var series = Preview.Series[i];
            var fields = DesignField.Series(series).ToList();
            if (series is ColumnSeries)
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
                var name = Preview.Series.Count == 1 ? "Nhãn dữ liệu" : $"Nhãn chuỗi {i + 1}";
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
            throw new FormatException($"Kiểm tra lại {invalid.First().Label}. Dùng dấu chấm cho số thập phân.");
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
        foreach (var series in Preview.Series)
        {
            if (series is HeatMapSeries heat && heat.Minimum >= heat.Maximum)
            {
                throw new FormatException("Cận dưới của Heatmap phải nhỏ hơn cận trên.");
            }

            double? limit = series switch
            {
                GaugeSeries gauge => gauge.Maximum,
                RadarSeries => Preview.RadarMaximum,
                _ => null
            };

            if (limit.HasValue && series.Items.Any(p => p.Y > limit))
            {
                throw new FormatException("Giới hạn phải lớn hơn hoặc bằng giá trị lớn nhất trong dữ liệu.");
            }
        }

        var xml = Export();
        ChartXml.Apply(source, xml);
        Result = xml;
    }

    internal static bool IsInputError(Exception e)
        => e is FormatException or ArgumentException or XmlException or OverflowException;
}
