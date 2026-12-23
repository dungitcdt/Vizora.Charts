using System;
using System.ComponentModel;
using System.Linq;
using Vizora.Charts.Samples;
using Forms = System.Windows.Forms;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestInspector(SeriesInspector inspector, ChartModel model)
    {
        var grid = Descendants(inspector).OfType<Forms.PropertyGrid>().Single();
        var selector = Descendants(inspector).OfType<Forms.ComboBox>().Single();
        Check(grid.SelectedObjects.Length == 3, "PropertyGrid initially selects the complete area stack");
        foreach (ICustomTypeDescriptor item in grid.SelectedObjects)
        {
            var properties = item.GetProperties();
            var stacking = properties["Stacking"]!;
            stacking.SetValue(item.GetPropertyOwner(stacking), StackMode.Percent);
            Check(properties["Items"] == null && properties["Tension"] != null, "Inspector exposes style fields");
        }
        Check(model.Series.Cast<AreaSeries>().All(s => s.Stacking == StackMode.Percent), "Inspector edits live series");
        selector.SelectedIndex = 2;
        var selected = (ICustomTypeDescriptor)grid.SelectedObject;
        var marker = selected.GetProperties()["MarkerType"]!;
        marker.SetValue(selected.GetPropertyOwner(marker), MarkerType.Triangle);
        Check(((AreaSeries)model.Series[1]).MarkerType == MarkerType.Triangle &&
            ((AreaSeries)model.Series[0]).MarkerType != MarkerType.Triangle, "Inspector switches active series");
    }

    private static void TestLineOptions()
    {
        var model = new ChartModel();
        model.Legend.Visible = false;
        var renderer = new ChartRenderer();
        Probe Render()
        {
            var probe = new Probe();
            renderer.Draw(probe, model, 780, 400);
            return probe;
        }

        var area = new AreaSeries
        {
            ShowMarkers = false,
            Items = new[] { new ChartPoint("A", 10), new ChartPoint("B", 30), new ChartPoint("C", 50) }
        };
        model.Series.Add(area);
        var straight = Render();
        Check(straight.Segments == 2 && area.LineType == LineType.Straight, "Straight default");
        foreach (var type in new[] { LineType.StepBefore, LineType.Step, LineType.StepAfter })
        {
            area.LineType = type;
            var path = Render().Polygons.Single();
            var x = straight.Polygons[0];
            var edge = type == LineType.StepBefore ? x[0].X :
                type == LineType.StepAfter ? x[1].X : (x[0].X + x[1].X) / 2;
            Check(Math.Abs(path[1].X - edge) < .001, "Step alignment " + type);
        }

        area.LineType = LineType.Spline;
        area.Tension = 0;
        var smooth = Render().Polygons.Single();
        area.Tension = 1;
        Check(smooth.Length > 6 && !smooth.SequenceEqual(Render().Polygons.Single()), "Spline tension changes area path");
        area.Stacking = StackMode.Percent;
        var other = new AreaSeries
        {
            LineType = area.LineType,
            Tension = area.Tension,
            Stacking = area.Stacking,
            ShowMarkers = false,
            Items = new[] { new ChartPoint("A", 30), new ChartPoint("B", 30), new ChartPoint("C", 10) }
        };
        model.Series.Add(other);
        var stacked = Render();
        var first = stacked.Polygons[0];
        var second = stacked.Polygons[1];
        Check(first.Take(first.Length / 2).SequenceEqual(second.Reverse().Take(second.Length / 2)) &&
            second.Take(second.Length / 2).All(p => p.Y == second[0].Y), "Continuous 100% area boundaries");
        Check(renderer.HitTest(first[0].X, (first[0].Y + first.Last().Y) / 2)?.Contains("25%") == true,
            "Area tooltip includes contribution");
        other.LineType = LineType.StepAfter;
        var mixed = Render().Polygons;
        Check(mixed[0].Take(first.Length / 2).SequenceEqual(mixed[1].Reverse().Take(first.Length / 2)),
            "Stacked step area follows the lower spline");
        area.MarkerSize = 14;
        area.MarkerType = MarkerType.Diamond;
        area.ShowMarkers = true;
        area.DashStyle = DashStyle.DashDot;
        var xml = ChartXml.Serialize(model);
        Check(ChartXml.Serialize(ChartXml.Deserialize(xml)) == xml, "Extended line and area XML");
        area.ShowMarkers = false;
        area.LineType = other.LineType = LineType.Straight;
        area.Stacking = other.Stacking = StackMode.Stacked;
        area.Items = new[] { new ChartPoint("A", -6), new ChartPoint("B", 10), new ChartPoint("C", 4) };
        other.Items = new[] { new ChartPoint("A", -3), new ChartPoint("B", -2), new ChartPoint("C", 7) };
        var signed = Render().Polygons;
        Check(signed[1][0].Y > signed[0][0].Y && signed[1].Last().Y == signed[0][0].Y &&
            signed[1][4].Y == signed[0][4].Y && signed[1][3].Y == signed[0][2].Y,
            "Area accumulates positive and negative values independently");
        model.Series.Clear();
        var line = new LineSeries { Items = area.Items };
        model.Series.Add(line);
        foreach (MarkerType type in Enum.GetValues(typeof(MarkerType)))
        {
            line.MarkerType = type;
            var probe = Render();
            Check(probe.Shapes.Count + probe.Polygons.Count + probe.Lines > straight.Lines, "Draw marker " + type);
        }
        line.ShowMarkers = false;
        foreach (DashStyle style in Enum.GetValues(typeof(DashStyle)))
        {
            line.DashStyle = style;
            Check(style == DashStyle.Solid ? Render().Segments == 2 : Render().Segments > 2, "Draw stroke " + style);
        }
    }
}
