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
    private int? trackColor;

    public GaugeSeries()
    {
        StartAngle = 45;
        SweepAngle = 270;
        CornerRadius = 6;
    }

    public double Maximum
    {
        get => maximum;
        set => Set(ref maximum, value > 0 && !double.IsInfinity(value)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    // Preserve the existing GaugeSeries accessors for compiled clients.
    public new double SweepAngle
    {
        get => base.SweepAngle;
        set => base.SweepAngle = value;
    }

    public new double CornerRadius
    {
        get => base.CornerRadius;
        set => base.CornerRadius = value;
    }

    public int? TrackColor
    {
        get => trackColor;
        set => Set(ref trackColor, value);
    }

    public override double InnerRadiusRatio => .08;

    public override void DrawSlice(ICircularCanvas canvas, SliceGeometry geometry, SliceInfo slice, bool selected)
        => base.DrawSlice(canvas, geometry, slice, selected);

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

        polygon.FillPolygon(arc.Outline ?? RoundedOutline(arc, corner), color, 255);
    }

    internal static IReadOnlyList<(double X, double Y)> RoundedOutline(SliceGeometry arc, double corner)
    {
        var start = arc.StartAngle;
        var end = start + arc.SweepAngle;
        var inner = arc.InnerRadius;
        var outer = arc.OuterRadius;
        var limit = inner > 0 ? inner : outer;
        var radius = Math.Min(corner, Math.Min((outer - inner) / 2, limit * arc.SweepAngle * Math.PI / 360));
        var points = new List<(double X, double Y)>();

        Edge(outer, 1, start, end);
        if (inner > 0)
        {
            Edge(inner, -1, end, start);
        }
        else
        {
            points.Add((arc.X, arc.Y));
        }
        return points;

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
