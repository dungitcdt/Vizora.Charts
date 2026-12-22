using System;
using System.Linq;
using Vizora.Charts.Samples;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestReports()
    {
        var renderer = new ChartRenderer();
        var chart = new ChartModel();
        Probe Draw()
        {
            var canvas = new Probe();
            renderer.Draw(canvas, chart, 960, 520);
            return canvas;
        }

        Gallery.Update(chart, Gallery.LabelsMode, 0);
        var bars = chart.Series[0];
        var sample = Draw();
        Check(sample.Labels.Contains("-32") && sample.Labels.Contains("+64") &&
            sample.Shapes.Count(b => b.Color == 0xE05263) == 2, "Signed labels and conditional colors");
        bars.PointColorProvider = p => p.Y > 100 ? 0x135790 : null;
        var custom = Draw();
        Check(custom.Shapes.Count(b => b.Color == 0x135790) == 2 &&
            custom.Shapes.Count(b => b.Color == 0xE05263) == 2, "Point provider overrides only matching values");
        var design = new ChartDesign(chart);
        design.Preview.Series[0].DataLabel.Visible = false;
        Check(bars.DataLabel.Visible, "Detached nested label options");
        design.Apply();
        Check(!bars.DataLabel.Visible && !Draw().Labels.Contains("+64") &&
            bars.PointColorProvider != null, "Apply labels without dropping callbacks");

        Gallery.Update(chart, Gallery.ExploreMode, 0);
        var report = Draw();
        var column = report.Shapes.First(s => s.Bounds.Width > 12 && s.Bounds.Width <= 70).Bounds;
        var x = column.X + column.Width / 2;
        var y = column.Y + column.Height / 2;
        var tip = renderer.HoverAt(x, y, 0, 0) ?? "";
        var overlay = new Probe();
        renderer.DrawHover(overlay);
        Check(chart.Series.All(s => tip.Contains(s.Name)) && tip.Contains("T1") && overlay.Lines >= 2,
            "Crosshair and shared tooltip at the same X");
        Check(report.Labels.Contains("Series") && report.Labels.Contains(112d.ToString("N1")), "Table shows formatted values");
        var legend = renderer.legendRows[2].Bounds;
        Check(renderer.ClickControl(legend.X + 2, legend.Y + 2) &&
            chart.RenderSeries.Count == 2 && chart.Series.Count == 3, "Legend hides only the projection");
        Draw();
        Check(renderer.legendRows.Count == 3 && !chart.IsSeriesVisible(chart.Series[2]), "Hidden entries remain clickable");
        Check(renderer.ClickControl(legend.X + 2, legend.Y + 2) && chart.RenderSeries.Count == 3,
            "Legend restores series");
        var compact = new Probe();
        renderer.Draw(compact, chart, 390, 510);
        Check(renderer.TableNext.HasValue && renderer.ClickControl(renderer.TableNext.Value.X + 4,
            renderer.TableNext.Value.Y + 4), "Paged table navigation");
        var secondPage = new Probe();
        renderer.Draw(secondPage, chart, 390, 510);
        Check(secondPage.Labels.Any(text => text.StartsWith("2/")), "Second data page");
        Gallery.Update(chart, Gallery.GuidesMode, 0);
        chart.StripLines.Add(new StripLine { OnXAxis = true, Start = .5, End = 2.5, Text = "Campaign" });
        var guide = Draw();
        Check(guide.Labels.Contains("Campaign"), "X-axis strip label");
        Check(guide.Labels.Contains($"Kế hoạch {120:N1} tấn") && guide.Labels.Contains(200d.ToString("N1")) &&
            guide.Labels.Contains(chart.AxisY.Title), "Manual axis and constant line");
        chart.ConstantLines[0].Statistic = LineStatistic.Median;
        chart.AxisX.LabelAngle = -30;
        chart.AxisY.Reversed = true;
        var xml = ChartXml.Serialize(chart);
        var saved = ChartXml.Deserialize(xml);
        Check(saved.AxisY.Interval == 40 && saved.AxisY.Reversed && saved.AxisX.LabelAngle == -30 &&
            saved.ConstantLines.Single().Statistic == LineStatistic.Median && saved.StripLines.First().Start == 120 && saved.StripLines.Last().OnXAxis,
            "Guides and axes round trip");
        var editor = new ChartDesign(chart);
        var first = editor.Sections().First();
        var page = editor.GuideActions(first).First().Run();
        Check(editor.Preview.ConstantLines.Count == 2 && chart.ConstantLines.Count == 1, "Add guide in preview");
        editor.GuideActions(editor.Sections().ElementAt(page)).Single().Run();
        Check(editor.Preview.ConstantLines.Count == 1, "Remove preview guide");

        var multiple = new ChartModel();
        foreach (ValueAxis axis in Enum.GetValues(typeof(ValueAxis)))
        {
            var factor = Math.Pow(10, (int)axis);
            multiple.Series.Add(new LineSeries
            {
                Axis = axis,
                Items = new[] { new ChartPoint("A", factor), new ChartPoint("B", 10 * factor) }
            });
            multiple.GetAxis(axis).Title = axis.ToString();
        }
        multiple.AxisY3.Logarithmic = true;
        var log = ValueScale.Create(multiple, new BarLayout(multiple.RenderSeries), ValueAxis.Third, 6)!;
        Check(Math.Abs(log.Ratio(Math.Sqrt(100 * 1000)) - .5) < .0001, "Logarithmic spacing");
        var axes = new Probe();
        renderer.Draw(axes, multiple, 1000, 460);
        Check(multiple.Series.All(s => axes.Labels.Contains(s.Axis.ToString())), "Four visible axes");

        Gallery.Update(chart, Gallery.DrillMode, 0);
        chart.AxisY.Reversed = false;
        chart.AxisX.LabelAngle = 0;
        PointInfo? detail = null;
        chart.DrillThrough += info => detail = info;
        for (int depth = 0; depth < 3; depth++)
        {
            var canvas = Draw();
            var hit = canvas.Shapes.First(s => s.Bounds.Width > 12 && s.Bounds.Width <= 70 && s.Bounds.Height > 30).Bounds;
            Check(renderer.ActivateAt(hit.X + hit.Width / 2, hit.Y + hit.Height / 2) &&
                chart.DrillDepth == Math.Min(depth + 1, 2), "Activate report level " + depth);
        }
        Check(detail?.Point.Category == "T1" && Gallery.Detail(detail).Contains("Tổng"), "Leaf opens detail");
        Check(renderer.DrillUp() && chart.DrillDepth == 1 && renderer.DrillUp() && chart.DrillDepth == 0,
            "Drill up restores parent levels");
    }
}
