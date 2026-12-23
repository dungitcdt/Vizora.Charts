using System.Linq;
using Vizora.Charts.Samples;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestLocalization()
    {
        var chart = new ChartModel();
        chart.Series.Add(new ColumnSeries());
        var renderer = new ChartRenderer();
        Probe Draw()
        {
            var canvas = new Probe();
            renderer.Draw(canvas, chart, 960, 520);
            return canvas;
        }

        var texts = chart.Localization;
        var keys = System.Enum.GetValues(typeof(ChartTextKey)).Cast<ChartTextKey>().ToArray();
        var defaults = new ChartLocalization();
        foreach (var language in new[] { "en", "vi" })
        {
            defaults.Language = language;
            Check(keys.All(key => !string.IsNullOrWhiteSpace(defaults[key])), "Complete text catalog " + language);
        }

        texts.SetCustomText("Back", "Custom action");
        Check(texts.GetCustomText("Back") == "Custom action" && texts[ChartTextKey.Back] == "‹ Back",
            "Application keys are independent of built-in text");
        Check(Draw().Labels.Contains("No data"), "English default");
        var changes = 0;
        chart.Changed += (_, _) => changes++;
        texts.Language = "vi-VN";
        Check(changes == 1 && Draw().Labels.Contains("Chưa có dữ liệu"), "Vietnamese repaint");
        texts[ChartTextKey.NoData] = "Waiting for input";
        Check(Draw().Labels.Contains("Waiting for input"), "Custom empty state");
        texts.Reset(ChartTextKey.NoData);
        texts.Language = "en-US";
        Gallery.Update(chart, Gallery.DrillMode, 0);
        var hit = Draw().Shapes.First(s => s.Bounds.Width > 12 && s.Bounds.Width <= 70 && s.Bounds.Height > 30).Bounds;
        Check(renderer.ActivateAt(hit.X + hit.Width / 2, hit.Y + hit.Height / 2) &&
            Draw().Labels.Contains("‹ Back"), "English drilldown");
        texts[ChartTextKey.Back] = "‹ Return to annual report";
        Check(Draw().Labels.Contains(texts[ChartTextKey.Back]) && texts[ChartTextKey.TreeMapBack] == texts[ChartTextKey.Back] &&
            chart.DrillDepth == 1, "Custom navigation preserves level");
        Check(renderer.ClickControl(110, 20) && chart.DrillDepth == 0, "Long navigation hit target");
        texts[ChartTextKey.TreeMapBack] = "Parent";
        Check(texts[ChartTextKey.TreeMapBack] == "Parent" && new ChartModel().Localization[ChartTextKey.Back] == "‹ Back",
            "Independent treemap and chart overrides");
        texts[ChartTextKey.DesignerApply] = "Save";
        var design = new ChartDesign(chart);
        Check(design.Text("Áp dụng") == "Save" && design.Text("Hủy") == "Cancel" &&
            design.Preview.Localization[ChartTextKey.Back] == texts[ChartTextKey.Back], "Designer inherits localization");
        Check(design.Preview.Localization.GetCustomText("Back") == "Custom action",
            "Designer preview inherits custom text");
        texts.SetCustomText("Back", null);
        Check(texts.GetCustomText("Back") == "Back", "Remove custom text");
        texts.Reset(ChartTextKey.DesignerApply);
        Check(design.Text("Áp dụng") == "Apply", "Restore designer defaults");
        var xml = ChartXml.Serialize(chart, false);
        ChartXml.Apply(chart, xml);
        Check(chart.Localization[ChartTextKey.Back] == "‹ Return to annual report", "Apply preserves app text");
    }
}
