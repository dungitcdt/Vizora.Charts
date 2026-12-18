using System;
using System.Linq;
using Vizora.Charts.Samples;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestSeriesStyles()
    {
        var renderer = new ChartRenderer();
        var chart = new ChartModel();
        chart.Legend.Visible = false;
        Probe Render()
        {
            var probe = new Probe();
            renderer.Draw(probe, chart, 800, 420);
            return probe;
        }

        foreach (var mode in new[] { Gallery.StyledColumnMode, Gallery.StyledBarMode })
        {
            Gallery.Update(chart, mode, 0);
            var series = (ColumnSeries)chart.Series.Single();
            var bars = Render().Shapes;
            var outer = bars[0].Bounds;
            var inner = bars[1].Bounds;
            Check(bars.Count == 2 * series.Items.Count && bars[0].Color == series.BorderColor &&
                inner.X == outer.X + series.BorderWidth && inner.Y == outer.Y + series.BorderWidth &&
                outer.Radius > 0 && inner.Radius == outer.Radius - series.BorderWidth, "Inset border " + mode);
            series.WidthRatio /= 2;
            var smaller = Render().Shapes[0].Bounds;
            Check(series.IsHorizontal ? smaller.Height == outer.Height / 2 : smaller.Width == outer.Width / 2,
                "Column and bar width " + mode);
        }

        Gallery.Update(chart, Gallery.HalfRingMode, 0);
        var ring = (DoughnutSeries)chart.Series[0];
        ring.CornerRadius = 0;
        ring.ExplodeDistance = 0;
        var sectors = Render().Sectors;
        var first = sectors[0].Geometry;
        Check(Math.Abs(sectors.Sum(s => s.Geometry.SweepAngle) - 180) < 1e-8 &&
            renderer.SliceAt(first.X, first.Y + first.OuterRadius * .8) == null &&
            renderer.SliceAt(first.X, first.Y - first.OuterRadius * .8) != null,
            "Half ring hit test leaves unused half blank");
        ring.CornerRadius = 12;
        var polygons = Render().Polygons;
        var corner = first.At(first.StartAngle + .05, first.OuterRadius - .1);
        Check(polygons.Count == sectors.Count && renderer.SliceAt(corner.X, corner.Y) == null,
            "Rounded sector excludes the clipped corner");

        Gallery.Update(chart, Gallery.ExplodedPieMode, 0);
        var pie = (PieSeries)chart.Series[0];
        Check(Render().Polygons.All(p => p.All(v => !double.IsNaN(v.X) && !double.IsNaN(v.Y))),
            "Rounded pie with zero inner radius");
        pie.CornerRadius = 0;
        var exploded = Render().Sectors;
        Check(exploded[0].Geometry.X != exploded[1].Geometry.X, "Exploded slices move their centers");

        Gallery.Update(chart, Gallery.NeckMode, 0);
        var funnel = (FunnelSeries)chart.Series[0];
        var stages = Render().Polygons;
        var bend = stages.Single(p => p.Length == 6);
        var last = stages.Last();
        var topWidth = stages[0][1].X - stages[0][0].X;
        Check(Math.Abs(last[1].X - last[0].X - topWidth * funnel.NeckWidth) < .001 &&
            renderer.HitTest(bend[2].X + 3, bend[2].Y + 1) == null, "Funnel neck geometry and hit test");
        funnel.Shape = FunnelShape.Pyramid;
        stages = Render().Polygons;
        Check(stages[0][0].X == stages[0][1].X && stages.Last()[2].X > stages.Last()[1].X,
            "Pyramid apex and base");

        Gallery.Update(chart, Gallery.OhlcMode, 0);
        var ohlc = Render();
        ((CandlestickSeries)chart.Series[0]).DisplayMode = CandleDisplayMode.Candlestick;
        var candles = Render();
        Check(ohlc.Shapes.Count == 0 && candles.Shapes.Count == chart.Series[0].Items.Count &&
            ohlc.Lines - candles.Lines == candles.Shapes.Count * 2, "OHLC has two ticks per price bar");

        Gallery.Update(chart, Gallery.RoundRadarMode, 0);
        var radar = (RadarSeries)chart.Series[0];
        var circle = Render();
        radar.GridShape = RadarGridShape.Polygon;
        radar.MarkerType = MarkerType.Circle;
        var polygon = Render();
        Check(circle.Lines > polygon.Lines && circle.Polygons.Count - polygon.Polygons.Count == radar.Items.Count,
            "Radar grid and shared marker painter");
    }
}
