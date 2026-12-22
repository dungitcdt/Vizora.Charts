using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using Vizora.Charts.Samples;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestAnalysis()
    {
        var histogram = ChartAnalysis.Histogram(new[] { -2d, -1, 0, 1, 2 }, 4);
        Check(histogram.Items.Select(p => p.Y).SequenceEqual(new double?[] { 1, 1, 1, 2 }),
            "Histogram includes maximum and assigns inner edges once");
        Check(ChartAnalysis.Histogram(new[] { 7d, 7 }).Items.Single().Y == 2, "Constant histogram");
        var chart = new ChartModel();
        chart.Series.Add(histogram);
        var probe = new Probe();
        new ChartRenderer().Draw(probe, chart, 850, 500);
        var first = probe.Shapes[0].Bounds;
        Check(Math.Abs(first.X + first.Width - probe.Shapes[1].Bounds.X) < .01, "Adjacent histogram bins");

        var pareto = ChartAnalysis.Pareto(new[]
        {
            new ChartPoint("A", 2), new ChartPoint("B", 1), new ChartPoint("B", 5)
        });
        Check(pareto.Bars.Items.First().Category == "B" && pareto.Cumulative.Items.First().Y == 75 &&
            pareto.Cumulative.Items.Last().Y == 100 && pareto.Cumulative.Axis == ValueAxis.Secondary,
            "Pareto groups, sorts and accumulates");
        chart.Series.Clear();
        chart.Series.Add(new AreaSeries
        {
            Items = new[] { ChartPoint.Range("A", 20, 30), ChartPoint.Range("B", 25, 34), ChartPoint.Range("C", 23, 32) }
        });
        probe = new Probe();
        new ChartRenderer().Draw(probe, chart, 800, 450);
        var polygon = probe.Polygons.Single();
        Check(polygon.Length == 6 && polygon[4].Y < polygon[5].Y && polygon[4].Y < polygon[3].Y,
            "Range Area follows every lower bound");
        var bound = new ChartModel();
        bound.Series.Add(new AreaSeries { XMember = "Day", YMember = "Max", LowMember = "Min" });
        bound.DataSource = new[] { new { Day = "A", Min = 2, Max = 7 }, new { Day = "B", Min = 3, Max = 8 } };
        Check(bound.DisplaySeries[0].Items[0].Low == 2 && bound.DisplaySeries[0].Items[1].Y == 8,
            "Range Area binding");

        for (int mode = Gallery.RangeAreaMode; mode <= Gallery.SelectorMode; mode++)
        {
            Gallery.Update(chart, mode, 0);
            var copy = ChartXml.Deserialize(ChartXml.Serialize(chart));
            Check(copy.Series[0].Items.SequenceEqual(chart.Series[0].Items) &&
                (mode != Gallery.BulletMode || ((BarSeries)copy.Series[0]).BulletTarget == 100) &&
                (mode != Gallery.HistogramMode || ((ColumnSeries)copy.Series[0]).FillCategoryBand),
                "Analysis XML " + mode);
            var svg = XElement.Parse(ChartExport.Svg(chart, 800, 440));
            var pdf = Encoding.ASCII.GetString(ChartExport.Pdf(chart, 800, 440));
            var offset = int.Parse(pdf.Split(new[] { "startxref\n" }, StringSplitOptions.None).Last().Split('\n')[0]);
            Check(svg.Descendants().Count(x => x.Name.LocalName == "path") > 10 &&
                pdf.StartsWith("%PDF-1.4") && pdf.Substring(offset, 4) == "xref" && pdf.EndsWith("%%EOF\n"),
                "Vector output " + mode);
            Gallery.UpdateData(chart, mode, 1);
        }
        var original = chart.Series[0].Items;
        var selector = new ChartRangeSelector(chart);
        selector.Select(2, 7);
        selector.Select(4, 5);
        Check(chart.Series[0].Items.SequenceEqual(original.Skip(4).Take(2)), "Repeated absolute range selection");
        selector.Reset();
        Check(chart.Series[0].Items.SequenceEqual(original), "Selector restores all points");
    }

    private static void VectorPreview()
    {
        var folder = Directory.CreateDirectory("artifacts/vector").FullName;
        var chart = new ChartModel();
        for (int i = 0; i < Gallery.Modes.Length; i++)
        {
            Gallery.Update(chart, i, 0);
            var name = Path.Combine(folder, "Sample-" + i);
            File.WriteAllText(name + ".svg", ChartExport.Svg(chart));
            File.WriteAllBytes(name + ".pdf", ChartExport.Pdf(chart));
        }
    }
}
