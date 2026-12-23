using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace Vizora.Charts;

public static class ChartXml
{
    public static string Serialize(ChartModel model, bool includeData = true)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        var root = new XElement("Chart", new XAttribute("Version", 1), new XAttribute("Data", includeData),
            Attributes(DesignField.General(model)), WriteTheme(model.Theme),
            new XElement("Legend", Attributes(DesignField.Legend(model.Legend))));

        foreach (var axis in Axes(model))
        {
            root.Add(new XElement(axis.Key, Attributes(AxisFields(axis.Key, axis.Value))));
        }
        foreach (var line in model.ConstantLines)
        {
            root.Add(new XElement("ConstantLine", Attributes(DesignField.Guide(line))));
        }
        foreach (var strip in model.StripLines)
        {
            root.Add(new XElement("StripLine", Attributes(DesignField.Guide(strip))));
        }

        foreach (var series in model.Series)
        {
            var node = new XElement("Series", new XAttribute("Type", series.GetType().Name),
                Attributes(DesignField.Series(series)));

            if (includeData)
            {
                node.Add(series.Items.Select(WritePoint));
            }

            root.Add(node);
        }

        return root.ToString();
    }

    internal static Dictionary<string, ChartAxis> Axes(ChartModel model) => new()
    {
        ["AxisX"] = model.AxisX,
        ["AxisY"] = model.AxisY,
        ["AxisY2"] = model.AxisY2,
        ["AxisY3"] = model.AxisY3,
        ["AxisY4"] = model.AxisY4
    };

    internal static IEnumerable<DesignField> AxisFields(string key, ChartAxis axis)
        => DesignField.Axis(axis).Where(f => f.Key != "Unit" || key is "AxisY3" or "AxisY4");

    private static IEnumerable<XAttribute> Attributes(IEnumerable<DesignField> fields)
        => fields.Select(field => new XAttribute(field.Key, field.Value));

    public static ChartModel Deserialize(string xml) => Read(xml, new ChartModel(), out _);

    public static void Apply(ChartModel target, string xml)
    {
        if (target == null)
        {
            throw new ArgumentNullException(nameof(target));
        }

        // Parse and run every setter on a detached copy before changing the live chart.
        var draft = Read(xml, target, out var data);
        if (draft.DataBindingError != null)
        {
            throw new FormatException(draft.DataBindingError);
        }
        target.BeginUpdate();

        try
        {
            target.PixelSnapping = draft.PixelSnapping;
            target.SharedTooltip = draft.SharedTooltip;
            target.Crosshair = draft.Crosshair;
            target.ShowDataTable = draft.ShowDataTable;
            var axes = Axes(target);
            foreach (var axis in Axes(draft))
            {
                Transfer(AxisFields(axis.Key, axis.Value), AxisFields(axis.Key, axes[axis.Key]));
            }
            target.ConstantLines.Clear();
            foreach (var line in draft.ConstantLines)
            {
                target.ConstantLines.Add((ConstantLine)line.CopyForDesign());
            }
            target.StripLines.Clear();
            foreach (var strip in draft.StripLines)
            {
                target.StripLines.Add((StripLine)strip.CopyForDesign());
            }
            target.Title = draft.Title;
            target.Theme = draft.Theme;
            target.RadarMaximum = draft.RadarMaximum;
            target.HideZeroValues = draft.HideZeroValues;
            target.NumberFormat = draft.NumberFormat;
            target.DateFormat = draft.DateFormat;
            target.ScaledNumberFormat = draft.ScaledNumberFormat;
            target.ScaleColumns = draft.ScaleColumns;
            target.NumericScaleUnit = draft.NumericScaleUnit;
            target.XAxisLabelMaxLength = draft.XAxisLabelMaxLength;
            target.SecondaryNumericScaleUnit = draft.SecondaryNumericScaleUnit;
            Transfer(DesignField.Legend(draft.Legend), DesignField.Legend(target.Legend));

            if (target.Series.Count == 0)
            {
                foreach (var series in draft.Series.ToArray())
                {
                    draft.Series.Remove(series);
                    target.Series.Add(series);
                }
            }
            else
            {
                for (var i = 0; i < draft.Series.Count; i++)
                {
                    Transfer(DesignField.Series(draft.Series[i]), DesignField.Series(target.Series[i]));
                    if (data)
                    {
                        target.Series[i].Items = draft.Series[i].Items;
                    }
                }
            }
        }
        finally
        {
            target.EndUpdate();
        }
    }

    private static void Transfer(IEnumerable<DesignField> source, IEnumerable<DesignField> destination)
    {
        var fields = destination.ToDictionary(f => f.Key);
        foreach (var field in source)
        {
            var target = fields[field.Key];
            if (target.Value != field.Value)
            {
                target.Set(field.Value);
            }
        }
    }

    internal static ChartModel Read(string xml, ChartModel source, out bool data)
    {
        var localization = source.Localization;
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = 64 * 1024 * 1024
        };

        using var reader = XmlReader.Create(new StringReader(xml), settings);
        var root = XDocument.Load(reader).Root ?? throw new FormatException(localization[ChartTextKey.XmlMissingChart]);
        var axisNames = Axes(source).Keys;
        if (root.Name != "Chart" || Required(localization, root, "Version") != "1" ||
            root.Elements("Legend").Count() != 1 || root.Elements("Theme").Count() != 1 ||
            root.Elements().Any(e => e.Name != "Series" && e.Name != "Theme" && e.Name != "Legend" &&
                e.Name != "ConstantLine" && e.Name != "StripLine" && !axisNames.Contains(e.Name.ToString())) ||
            axisNames.Any(key => root.Elements(key).Count() > 1) ||
            root.Elements().Any(e => e.Name != "Series" && e.HasElements))
        {
            throw new FormatException(localization[ChartTextKey.XmlInvalidVersion]);
        }

        data = XmlConvert.ToBoolean(Required(localization, root, "Data"));
        var result = new ChartModel
        {
            Legend = (ChartLegend)source.Legend.CopyForDesign(),
            Theme = ReadTheme(localization, root.Element("Theme")!),
            LabelFormatter = source.LabelFormatter,
            ValueFormatter = source.ValueFormatter,
            YAxisMinimumProvider = source.YAxisMinimumProvider,
            YAxisMaximumProvider = source.YAxisMaximumProvider,
            SecondaryValueFormatter = source.SecondaryValueFormatter
        };
        result.Localization.CopyFrom(source.Localization);
        foreach (var axis in Axes(result))
        {
            if (root.Element(axis.Key) is XElement node)
            {
                ReadFields(localization, node, AxisFields(axis.Key, axis.Value));
            }
        }
        foreach (var node in root.Elements("ConstantLine"))
        {
            var line = new ConstantLine();
            ReadFields(localization, node, DesignField.Guide(line));
            result.ConstantLines.Add(line);
        }
        foreach (var node in root.Elements("StripLine"))
        {
            var strip = new StripLine();
            ReadFields(localization, node, DesignField.Guide(strip));
            result.StripLines.Add(strip);
        }
        var nodes = root.Elements("Series").ToArray();

        if (source.Series.Count != 0 && nodes.Length != source.Series.Count)
        {
            throw new FormatException(localization[ChartTextKey.XmlSeriesCount]);
        }

        for (var i = 0; i < nodes.Length; i++)
        {
            var node = nodes[i];
            var type = Required(localization, node, "Type");
            var series = source.Series.Count == 0 ? Create(localization, type)
                : (SeriesBase)source.Series[i].CopyForDesign();

            if (series.GetType().Name != type)
            {
                throw new FormatException(localization.Format(ChartTextKey.XmlSeriesType, i + 1, series.GetType().Name));
            }

            ReadFields(localization, node, DesignField.Series(series), "Type");
            if (node.Elements().Any(e => e.Name != "Point") || (!data && node.HasElements))
            {
                throw new FormatException(localization[ChartTextKey.XmlDataMismatch]);
            }

            if (data)
            {
                series.Items = node.Elements("Point").Select(point => ReadSeriesPoint(localization, point, series)).ToArray();
                if (series is not WaterfallSeries && series.Items.Any(p => p.WaterfallKind != WaterfallPointKind.Change))
                {
                    throw new FormatException(localization[ChartTextKey.XmlWaterfallRequired]);
                }
                if (series is not TreeMapSeries && series.Items.Any(p => p.GroupPath != null))
                {
                    throw new FormatException(localization[ChartTextKey.XmlTreeMapRequired]);
                }
                if (series.Items.Any(p => (p.Row != null) != (series is HeatMapSeries)))
                {
                    throw new FormatException(localization[ChartTextKey.XmlHeatMapRequired]);
                }
                if (series.Items.Any(p => (p.Target != null) != (series is SankeySeries)))
                {
                    throw new FormatException(localization[ChartTextKey.XmlSankeyRequired]);
                }
            }

            if (series is not IRangeSeries { Stacking: StackMode.None } && series.Items.Any(p => p.IsRange))
            {
                throw new FormatException(localization[ChartTextKey.XmlRangeSeries]);
            }
            result.Series.Add(series);
        }

        ReadFields(localization, root, DesignField.General(result), "Version", "Data");
        ReadFields(localization, root.Element("Legend")!, DesignField.Legend(result.Legend));
        if (source.DataSource != null)
        {
            result.BindPreview(source.DataSource);
        }
        return result;
    }

    private static void ReadFields(ChartLocalization localization, XElement node, IEnumerable<DesignField> options, params string[] skip)
    {
        var fields = options.ToDictionary(f => f.Key);
        foreach (var attribute in node.Attributes())
        {
            var key = attribute.Name.ToString();
            if (skip.Contains(key))
            {
                continue;
            }

            if (!fields.TryGetValue(key, out var field))
            {
                throw new FormatException(localization.Format(ChartTextKey.XmlAttribute, key));
            }

            try
            {
                field.Set(attribute.Value);
            }
            catch (FormatException ex)
            {
                var label = localization.DesignerText(field.Label);
                throw new FormatException(localization.Format(ChartTextKey.InvalidField, label), ex);
            }
        }
    }

    private static SeriesBase Create(ChartLocalization localization, string type) => type switch
    {
        nameof(LineSeries) => new LineSeries(),
        nameof(AreaSeries) => new AreaSeries(),
        nameof(ColumnSeries) => new ColumnSeries(),
        nameof(BarSeries) => new BarSeries(),
        nameof(ScatterSeries) => new ScatterSeries(),
        nameof(BubbleSeries) => new BubbleSeries(),
        nameof(PieSeries) => new PieSeries(),
        nameof(DoughnutSeries) => new DoughnutSeries(),
        nameof(RadarSeries) => new RadarSeries(),
        nameof(CandlestickSeries) => new CandlestickSeries(),
        nameof(WaterfallSeries) => new WaterfallSeries(),
        nameof(GaugeSeries) => new GaugeSeries(),
        nameof(SankeySeries) => new SankeySeries(),
        nameof(FunnelSeries) => new FunnelSeries(),
        nameof(HeatMapSeries) => new HeatMapSeries(),
        nameof(TreeMapSeries) => new TreeMapSeries(),
        _ => throw new FormatException(localization.Format(ChartTextKey.XmlApply, type))
    };

    private static string Required(ChartLocalization localization, XElement node, string name)
        => (string?)node.Attribute(name) ?? throw new FormatException(localization.Format(ChartTextKey.XmlMissing, name, node.Name));

    private static XElement WriteTheme(ChartTheme theme)
    {
        if (theme == ChartTheme.Light || theme == ChartTheme.Dark)
        {
            return new XElement("Theme", theme == ChartTheme.Dark ? "Dark" : "Light");
        }

        var colors = new[] { theme.Background, theme.Foreground, theme.Muted,
            theme.Grid, theme.Baseline, theme.Highlight }.Concat(theme.Palette);
        return new XElement("Theme", string.Join(",", colors.Select(DesignField.Hex)));
    }

    private static ChartTheme ReadTheme(ChartLocalization localization, XElement node)
    {
        if (node.Value == "Light" || node.Value == "Dark")
        {
            return node.Value == "Dark" ? ChartTheme.Dark : ChartTheme.Light;
        }

        var rgb = node.Value.Split(',').Select(DesignField.ParseColor).ToArray();
        if (rgb.Length < 7)
        {
            throw new FormatException(localization[ChartTextKey.XmlPalette]);
        }

        return new ChartTheme(rgb[0], rgb[1], rgb[2], rgb[3], rgb[4], rgb[5], rgb.Skip(6).ToArray());
    }

    private static XElement WritePoint(ChartPoint p)
    {
        if (p.WaterfallKind != WaterfallPointKind.Change)
        {
            return new XElement("Point", new XAttribute("Waterfall", p.WaterfallKind),
                new XAttribute("Label", p.Category!),
                p.WaterfallKind == WaterfallPointKind.Start ? new XAttribute("Value", p.Y!.Value) : null);
        }

        if (p.GroupPath != null)
        {
            return new XElement("Point", new XAttribute("Group", p.GroupPath),
                new XAttribute("Label", p.Category!), new XAttribute("Value", p.Y!.Value));
        }

        if (p.Row != null)
        {
            return new XElement("Point", new XAttribute("Column", p.Column!), new XAttribute("Row", p.Row),
                p.Y.HasValue ? new XAttribute("Value", p.Y.Value) : null);
        }

        if (p.Target != null)
        {
            return new XElement("Point", new XAttribute("Source", p.Source!),
                new XAttribute("Target", p.Target), new XAttribute("Value", p.Y!.Value));
        }

        var node = new XElement("Point", p.Kind switch
        {
            AxisKind.Category => new XAttribute("Category", p.Category!),
            AxisKind.DateTime => new XAttribute("Date", p.Date),
            _ => new XAttribute("X", p.X)
        });

        if (p.PivotKey != null)
        {
            node.Add(new XAttribute("PivotKey", p.PivotKey));
        }
        if (p.IsRange)
        {
            node.Add(new XAttribute("Low", p.Low!.Value), new XAttribute("High", p.High!.Value));
            return node;
        }
        if (p.Y.HasValue)
        {
            node.Add(new XAttribute("Y", p.Y.Value));
        }

        if (p.Open.HasValue)
        {
            node.Add(new XAttribute("Open", p.Open.Value), new XAttribute("High", p.High!.Value),
                new XAttribute("Low", p.Low!.Value));
        }
        else if (p.Size != 1)
        {
            node.Add(new XAttribute("Size", p.Size));
        }

        return node;
    }

    private static ChartPoint ReadSeriesPoint(ChartLocalization localization, XElement node, SeriesBase series)
    {
        var key = (string?)node.Attribute("PivotKey");
        if (series.PivotMember.Length == 0 && key == null)
        {
            return ReadPoint(localization, node);
        }
        if (string.IsNullOrWhiteSpace(key) || series.PivotMember.Length == 0 || !PivotTable.Supports(series) ||
            node.Attributes().Any(a => a.Name.ToString() is not ("Category" or "Date" or "X" or "Y" or "PivotKey")))
        {
            throw new FormatException(localization[ChartTextKey.XmlPivotPoint]);
        }
        var copy = new XElement(node);
        copy.Attribute("PivotKey")!.Remove();
        return new ChartPoint(ReadPoint(localization, copy), key!);
    }

    private static ChartPoint ReadPoint(ChartLocalization localization, XElement node)
    {
        if (!node.HasElements && node.Attribute("Waterfall") is XAttribute marker)
        {
            var name = Required(localization, node, "Label");
            var count = node.Attributes().Count();
            return marker.Value switch
            {
                "Start" when count == 3 => ChartPoint.WaterfallStart(name, XmlConvert.ToDouble(Required(localization, node, "Value"))),
                "Subtotal" when count == 2 => ChartPoint.WaterfallSubtotal(name),
                "Total" when count == 2 => ChartPoint.WaterfallTotal(name),
                _ => throw new FormatException(localization[ChartTextKey.XmlWaterfallPoint])
            };
        }

        if (!node.HasElements && node.Attributes().Count() == 3 && node.Attribute("Group") != null)
        {
            return ChartPoint.Tile(Required(localization, node, "Group"), Required(localization, node, "Label"),
                XmlConvert.ToDouble(Required(localization, node, "Value")));
        }

        if (!node.HasElements && node.Attribute("Row") != null &&
            node.Attributes().All(a => a.Name.ToString() is "Column" or "Row" or "Value"))
        {
            return ChartPoint.Cell(Required(localization, node, "Column"), Required(localization, node, "Row"), (double?)node.Attribute("Value"));
        }

        if (!node.HasElements && node.Attributes().Count() == 3 && node.Attribute("Target") != null)
        {
            return new ChartPoint(Required(localization, node, "Source"), Required(localization, node, "Target"),
                XmlConvert.ToDouble(Required(localization, node, "Value")));
        }

        if (node.HasElements || node.Attributes().Any(a => a.Name.ToString() is not
            ("Category" or "Date" or "X" or "Y" or "Size" or "Open" or "High" or "Low")))
        {
            throw new FormatException(localization[ChartTextKey.XmlPointAttribute]);
        }

        var label = (string?)node.Attribute("Category");
        var date = (DateTime?)node.Attribute("Date");
        var x = (double?)node.Attribute("X");
        var y = (double?)node.Attribute("Y");
        var size = (double?)node.Attribute("Size");
        var open = (double?)node.Attribute("Open");
        var high = (double?)node.Attribute("High");
        var low = (double?)node.Attribute("Low");

        if ((label != null ? 1 : 0) + (date.HasValue ? 1 : 0) + (x.HasValue ? 1 : 0) != 1 ||
            (size.HasValue && (!x.HasValue || open.HasValue)) ||
            (y.HasValue && (double.IsNaN(y.Value) || double.IsInfinity(y.Value))))
        {
            throw new FormatException(localization[ChartTextKey.XmlPoint]);
        }

        if (open == null && y == null && size == null && low is double start && high is double end)
        {
            if (!(start <= end) || double.IsInfinity(start) || double.IsInfinity(end))
            {
                throw new FormatException(localization[ChartTextKey.XmlRange]);
            }
            return label != null ? ChartPoint.Range(label, start, end)
                : date.HasValue ? ChartPoint.Range(date.Value, start, end)
                : ChartPoint.Range(x!.Value, start, end);
        }

        if (open.HasValue || high.HasValue || low.HasValue)
        {
            if (open is not double o || high is not double h || low is not double l || y is not double c)
            {
                throw new FormatException(localization[ChartTextKey.XmlCandlePrices]);
            }

            return label != null ? new ChartPoint(label, o, h, l, c)
                : date.HasValue ? new ChartPoint(date.Value, o, h, l, c)
                : new ChartPoint(x!.Value, o, h, l, c);
        }

        return label != null ? new ChartPoint(label, y)
            : date.HasValue ? new ChartPoint(date.Value, y)
            : new ChartPoint(x!.Value, y, size ?? 1);
    }
}
