using System;
using System.Linq;
using Unit = Vizora.Charts.BravoNumericScaleUnitEnum;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestNumericScale()
    {
        var model = new ChartModel();
        Check(model.NumericScaleUnit == Unit.None && model.FormatValue(1234) == 1234d.ToString("N1"), "Default scale");
        foreach (Unit unit in Enum.GetValues(typeof(Unit)))
        {
            model.NumericScaleUnit = unit;
            var factor = unit == Unit.None ? 1 : Math.Pow(10, (int)unit + 2);
            var pattern = unit == Unit.None ? "N1" : "N2";
            Check(model.FormatValue(-2.5 * factor) == (-2.5).ToString(pattern)
                && model.FormatValue(0) == 0d.ToString(pattern), "Scale " + unit);
        }

        model.NumericScaleUnit = Unit.Million;
        model.SecondaryValueFormatter = v => $"{v}%";
        Check(model.FormatValue(5_000_000, ValueAxis.Secondary) == "5%", "Secondary inherits scale");
        model.SecondaryNumericScaleUnit = Unit.None;
        Check(model.FormatValue(5, ValueAxis.Secondary) == "5%", "Secondary scale override");

        model.ValueFormatter = v => $"[{v}]";
        var items = new[] { new ChartPoint("A", 2_000_000), new ChartPoint("B", 2_000_000) };
        model.Series.Add(new ColumnSeries { Items = items });
        var renderer = new ChartRenderer();
        var probe = new Probe();
        renderer.Draw(probe, model, 900, 450);
        var bar = probe.Last;
        Check(probe.Labels.Contains("[2]") &&
            renderer.HitTest(bar.X + bar.Width / 2, bar.Y + 1)?.Contains("[2]") == true,
            "Axis and tooltip format scaled values once");

        model.Series.Clear();
        model.Series.Add(new PieSeries { Items = items });
        probe = new Probe();
        renderer.Draw(probe, model, 900, 450);
        var sector = probe.Sectors.First().Geometry;
        var slice = renderer.SliceAt(sector.X + sector.OuterRadius * .8, sector.Y);
        Check(slice?.ValueText == "[2]" && slice.Value == 2_000_000 && slice.Percentage == 50,
            "Pie scales text only");

        var design = new ChartDesign(model);
        design.Preview.NumericScaleUnit = Unit.Thousand;
        design.Apply();
        var xml = ChartXml.Serialize(model);
        var saved = ChartXml.Deserialize(xml);
        Check(saved.NumericScaleUnit == Unit.Thousand && saved.SecondaryNumericScaleUnit == Unit.None
            && model.FormatValue(2_000_000) == "[2000]", "Designer and XML scale");
        var legacy = ChartXml.Deserialize(xml.Replace(" NumericScaleUnit=\"Thousand\"", "")
            .Replace(" SecondaryNumericScaleUnit=\"None\"", ""));
        Check(legacy.NumericScaleUnit == Unit.None && legacy.SecondaryNumericScaleUnit == null,
            "Legacy XML defaults");
        try
        {
            model.NumericScaleUnit = (Unit)255;
            Check(false, "Reject invalid scale");
        }
        catch (ArgumentOutOfRangeException)
        {
            Check(model.NumericScaleUnit == Unit.Thousand, "Invalid scale leaves model unchanged");
        }
    }
}
