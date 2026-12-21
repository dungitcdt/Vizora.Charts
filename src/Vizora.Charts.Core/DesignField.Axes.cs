using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Vizora.Charts;

internal sealed partial class DesignField
{
    private static DesignField Optional(string key, string label, Func<double?> read, Action<double?> set)
        => new(key, label, () => read() is double n ? XmlConvert.ToString(n) : "",
            text => set(text.Length == 0 ? null : XmlConvert.ToDouble(text)));

    internal static IEnumerable<DesignField> Labels(DataLabel l)
    {
        yield return Toggle("DataLabelVisible", "Hiện giá trị", () => l.Visible, v => l.Visible = v);
        yield return Choice("DataLabelPosition", "Vị trí", () => l.Position, v => l.Position = v,
            "Tự động", "Giữa", "Trong đầu", "Trong cuối", "Ngoài cuối", "Trên", "Dưới", "Trái", "Phải");
        yield return new DesignField("DataLabelFormat", "Định dạng số", () => l.Format, v => l.Format = v);
        yield return Number("DataLabelAngle", "Góc xoay", () => l.Angle, v => l.Angle = v);
        yield return Number("DataLabelPadding", "Khoảng đệm", () => l.Padding, v => l.Padding = v);
        yield return Number("DataLabelRadius", "Bo góc", () => l.CornerRadius, v => l.CornerRadius = v);
        yield return Toggle("DataLabelOverlap", "Cho phép chồng nhãn", () => l.AllowOverlap, v => l.AllowOverlap = v);
        yield return Color("DataLabelTextColor", "Chữ", () => l.TextColor, v => l.TextColor = v);
        yield return Color("DataLabelBackgroundColor", "Nền", () => l.BackgroundColor, v => l.BackgroundColor = v);
    }

    internal static IEnumerable<DesignField> Axis(ChartAxis axis)
    {
        yield return Toggle("AxisVisible", "Hiện trục", () => axis.Visible, v => axis.Visible = v);
        yield return new DesignField("AxisTitle", "Tiêu đề", () => axis.Title, v => axis.Title = v);
        yield return Toggle("Reversed", "Đảo chiều", () => axis.Reversed, v => axis.Reversed = v);
        if (axis is CategoryAxis x)
        {
            yield return new DesignField("LabelInterval", "Bước nhãn", () => XmlConvert.ToString(x.LabelInterval),
                v => x.LabelInterval = XmlConvert.ToInt32(v));
            yield return Number("LabelAngle", "Góc xoay", () => x.LabelAngle, v => x.LabelAngle = v);
            yield return Toggle("AutoRotate", "Tự xoay", () => x.AutoRotate, v => x.AutoRotate = v);
            yield return Toggle("WrapLabels", "Xuống dòng", () => x.WrapLabels, v => x.WrapLabels = v);
        }
        if (axis is NumericAxis y)
        {
            yield return Optional("Minimum", "Thấp nhất", () => y.Minimum, v => y.Minimum = v);
            yield return Optional("Maximum", "Cao nhất", () => y.Maximum, v => y.Maximum = v);
            yield return Optional("Interval", "Bước chia", () => y.Interval, v => y.Interval = v);
            yield return Toggle("Logarithmic", "Logarit", () => y.Logarithmic, v => y.Logarithmic = v);
            var names = new[] { "" }.Concat(Enum.GetNames(typeof(BravoNumericScaleUnitEnum))).ToArray();
            yield return new DesignField("Unit", "Đơn vị", () => y.NumericScaleUnit?.ToString() ?? "",
                v => y.NumericScaleUnit = v == "" ? null : (BravoNumericScaleUnitEnum)Enum.Parse(typeof(BravoNumericScaleUnitEnum), v),
                names, names.Select(n => n.Length == 0 ? "Theo biểu đồ" : n).ToArray());
        }
        yield return Toggle("ShowGrid", "Đường lưới", () => axis.ShowGrid, v => axis.ShowGrid = v);
        yield return Number("GridWidth", "Độ dày", () => axis.GridWidth, v => axis.GridWidth = v);
        yield return Choice("GridDashStyle", "Kiểu nét", () => axis.GridDashStyle, v => axis.GridDashStyle = v, "Liền", "Đứt", "Chấm");
        yield return Color("GridColor", "Lưới", () => axis.GridColor, v => axis.GridColor = v);
    }

    internal static IEnumerable<DesignField> Guide(AxisGuide guide)
    {
        yield return new DesignField("Text", "Nhãn", () => guide.Text, v => guide.Text = v);
        yield return Choice("Axis", "Trục", () => guide.Axis, v => guide.Axis = v, "Y", "Y2", "Y3", "Y4");
        yield return Color("Color", "Màu", () => guide.Color, v => guide.Color = v ?? 0xD97706);
        if (guide is ConstantLine line)
        {
            yield return Choice("Statistic", "Giá trị", () => line.Statistic, v => line.Statistic = v,
                "Tùy chỉnh", "Trung bình", "Thấp nhất", "Cao nhất", "Trung vị");
            yield return Number("Value", "Mức", () => line.Value, v => line.Value = v);
            yield return Number("Width", "Độ dày", () => line.Width, v => line.Width = v);
            yield return Choice("DashStyle", "Kiểu nét", () => line.DashStyle, v => line.DashStyle = v, "Liền", "Đứt", "Chấm");
        }
        if (guide is StripLine strip)
        {
            yield return Toggle("OnXAxis", "Theo trục X", () => strip.OnXAxis, v => strip.OnXAxis = v);
            yield return Number("Start", "Từ", () => strip.Start, v => strip.Start = v);
            yield return Number("End", "Đến", () => strip.End, v => strip.End = v);
            yield return Number("Opacity", "Độ đậm (0–1)", () => strip.Opacity, v => strip.Opacity = v);
        }
    }
}
