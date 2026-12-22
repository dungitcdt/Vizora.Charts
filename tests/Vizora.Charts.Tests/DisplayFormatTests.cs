using System;
using System.Globalization;
using System.Linq;
using Vizora.Charts.Samples;
using Unit = Vizora.Charts.BravoNumericScaleUnitEnum;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestDisplayFormats()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            foreach (var culture in new[] { "vi-VN", "en-US" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                var model = new ChartModel { NumericScaleUnit = Unit.Thousand };
                var day = new DateTime(2026, 12, 17);
                var point = new ChartPoint(day, 1234567);
                var revenue = new ColumnSeries { Name = "Revenue", Items = new[] { point } };
                var count = new ColumnSeries { Name = "Count", Items = new[] { new ChartPoint(day, 287654) } };
                model.Series.Add(revenue);
                model.Series.Add(count);
                Check(model.NumberFormat == "N1" && model.ScaledNumberFormat == "N2" &&
                    model.ScaleColumns == "*" && model.DateFormat == "d" &&
                    model.FormatLabel(point) == day.ToString("d") &&
                    model.FormatValue(1234567) == 1234.567.ToString("N2"), "Format defaults " + culture);

                model.ScaleColumns = "Amount, revenue ; Units";
                model.NumberFormat = "N0";
                model.DateFormat = "yyyy-MM-dd";
                model.ScaledNumberFormat = "F3";
                Check(model.FormatSeriesValue(1234567, revenue) == 1234.567.ToString("F3") &&
                    model.FormatSeriesValue(287654, count) == 287654d.ToString("N0") &&
                    model.FormatValue(1000) == 1000d.ToString("N0") &&
                    model.FormatLabel(new ChartPoint(1234d, 1)) == 1234d.ToString("N0"),
                    "Mixed axis and numeric X " + culture);
                model.ShowDataTable = true;
                model.SharedTooltip = true;
                var renderer = new ChartRenderer();
                var probe = new Probe();
                renderer.Draw(probe, model, 1000, 500);
                Check(probe.Labels.Contains("2026-12-17") && probe.Labels.Contains(1234.567.ToString("F3")) &&
                    probe.Labels.Contains(287654d.ToString("N0")), "Date and data table " + culture);
                Check(model.FormatDataLabel(287654, count, "F2") == 287654d.ToString("F2") &&
                    model.FormatDataLabel(1234567, revenue, "F2") == 1234.567.ToString("F2"),
                    "Independent data label format respects scale list " + culture);

                count.Axis = ValueAxis.Secondary;
                Check(model.FormatValue(1234567) == 1234.567.ToString("F3") &&
                    model.FormatValue(287654, ValueAxis.Secondary) == 287654d.ToString("N0"),
                    "Separate axis formats " + culture);
                model.SecondaryNumericScaleUnit = Unit.None;
                model.ScaleColumns = "*";
                Check(model.FormatSeriesValue(1000, count) == 1000d.ToString("N0"), "Secondary None " + culture);
                model.ScaleColumns = "";
                Check(model.FormatSeriesValue(1234567, revenue) == 1234567d.ToString("N0"),
                    "Empty list disables scaling " + culture);
                model.ScaleColumns = "Revenue";
                model.ValueFormatter = value => $"[{value}]";
                model.LabelFormatter = _ => "Day";
                Check(model.FormatSeriesValue(1000, revenue) == "[1]" && model.FormatLabel(point) == "Day" &&
                    revenue.Items[0].Y == 1234567, "Delegate priority and raw data " + culture);
                var editor = new ChartDesign(model);
                editor.Preview.DateFormat = "dd MMM";
                editor.Apply();
                var saved = ChartXml.Deserialize(ChartXml.Serialize(model));
                Check(saved.NumberFormat == "N0" && saved.DateFormat == "dd MMM" &&
                    saved.ScaledNumberFormat == "F3" && saved.ScaleColumns == "Revenue", "Formats XML " + culture);
                try
                {
                    saved.DateFormat = "%";
                    throw new Exception("Invalid format accepted");
                }
                catch (FormatException)
                {
                    Check(saved.DateFormat == "dd MMM", "Invalid pattern preserves previous setting");
                }
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }

        var pivot = new ChartModel();
        Gallery.Update(pivot, Gallery.PivotMode, 0);
        pivot.NumericScaleUnit = Unit.Thousand;
        pivot.ScaleColumns = "sales";
        Check(pivot.DisplaySeries.All(s => pivot.FormatSeriesValue(1500, s) == 1.5.ToString("N2")),
            "Pivot uses original YMember");
        pivot.ScaleColumns = pivot.DisplaySeries.First().Name;
        Check(pivot.DisplaySeries.All(s => pivot.FormatSeriesValue(1500, s) == 1500d.ToString("N1")),
            "Pivot captions do not act as column names");
    }
}
