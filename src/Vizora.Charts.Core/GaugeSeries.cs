using System;
using System.Collections.Generic;

namespace Vizora.Charts;

public interface IRotatedTextCanvas : IChartCanvas
{
    void RotatedText(string text, double x, double y, double angle, double size, int color, bool bold);
}

// A pie with one independent, concentric scale per item, from inside to outside.
public class GaugeSeries : PieSeries
{
    private double maximum = 100;
    private double sweepAngle = 270;
    private double cornerRadius = 6;
    private int? trackColor;

    public GaugeSeries()
    {
        StartAngle = 45;
    }

    public double Maximum
    {
        get => maximum;
        set => Set(ref maximum, value > 0 && !double.IsInfinity(value)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    public double SweepAngle
    {
        get => sweepAngle;
        set => Set(ref sweepAngle, value > 0 && value <= 360
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    public double CornerRadius
    {
        get => cornerRadius;
        set => Set(ref cornerRadius, value >= 0 && !double.IsInfinity(value)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    public int? TrackColor
    {
        get => trackColor;
        set => Set(ref trackColor, value);
    }

    public override double InnerRadiusRatio => .08;

    public override void DrawSlice(ICircularCanvas canvas, SliceGeometry geometry, SliceInfo slice, bool selected)
    {
        if (canvas is MotionScene scene)
        {
            scene.FillGauge(geometry, slice.Color, CornerRadius);
            return;
        }

        PaintArc(canvas, geometry, slice.Color, CornerRadius);
    }

    internal static void PaintArc(ICircularCanvas canvas, SliceGeometry arc, int color, double corner)
    {
        if (arc.SweepAngle <= 0)
        {
            return;
        }

        if (corner == 0 || arc.SweepAngle >= 360 || canvas is not IPolygonCanvas polygon)
        {
            canvas.FillSector(arc, color);
            return;
        }

        var start = arc.StartAngle;
        var end = start + arc.SweepAngle;
        var inner = arc.InnerRadius;
        var outer = arc.OuterRadius;
        var radius = Math.Min(corner, Math.Min((outer - inner) / 2, inner * arc.SweepAngle * Math.PI / 360));
        var points = new List<(double X, double Y)>();

        Edge(outer, 1, start, end);
        Edge(inner, -1, end, start);
        polygon.FillPolygon(points, color, 255);
        return;

        void Edge(double r, int direction, double from, double to)
        {
            var offset = direction * radius / r * 180 / Math.PI;
            var inset = r - direction * radius;
            var first = from + offset;
            var last = to - offset;

            Round(arc.At(from, inset), arc.At(from, r), arc.At(first, r));

            var steps = (int)Math.Ceiling(Math.Abs(last - first) / 2);

            for (var i = 1; i < steps; i++)
            {
                points.Add(arc.At(first + (last - first) * i / steps, r));
            }

            Round(arc.At(last, r), arc.At(to, r), arc.At(to, inset));
        }

        void Round((double X, double Y) a, (double X, double Y) b, (double X, double Y) c)
        {
            for (var i = 0; i <= 6; i++)
            {
                var t = i / 6.0;
                var u = 1 - t;
                points.Add((u * u * a.X + 2 * t * u * b.X + t * t * c.X,
                    u * u * a.Y + 2 * t * u * b.Y + t * t * c.Y));
            }
        }
    }
}