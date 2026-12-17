using System;
using System.Collections.Generic;

namespace Vizora.Charts;

public interface ICircularCanvas : IChartCanvas
{
    void FillSector(SliceGeometry sector, int color);
}

// Degrees clockwise from the positive X direction. The start ray belongs to this slice.
public readonly struct SliceGeometry
{
    public double X
    {
        get;
    }

    public double Y
    {
        get;
    }

    public double InnerRadius
    {
        get;
    }

    public double OuterRadius
    {
        get;
    }

    public double StartAngle
    {
        get;
    }

    public double SweepAngle
    {
        get;
    }

    public SliceGeometry(double x, double y, double inner, double outer, double start, double sweep)
    {
        X = x;
        Y = y;
        InnerRadius = inner;
        OuterRadius = outer;
        StartAngle = start;
        SweepAngle = sweep;
    }

    public (double X, double Y) At(double degrees, double radius)
    {
        var radians = degrees * Math.PI / 180;
        return (X + radius * Math.Cos(radians), Y + radius * Math.Sin(radians));
    }

    public bool Contains(double x, double y)
    {
        double dx = x - X, dy = y - Y, distance = dx * dx + dy * dy;
        if (distance < InnerRadius * InnerRadius - 1e-8 || distance > OuterRadius * OuterRadius + 1e-8)
            return false;
        if (SweepAngle >= 360) return true;
        var angle = (Math.Atan2(dy, dx) * 180 / Math.PI - StartAngle) % 360;
        if (angle < 0) angle += 360;
        // Snap floating-point noise on a shared ray to the following sector.
        if (360 - angle < 1e-10) angle = 0;
        return angle < SweepAngle - 1e-10;
    }
}

public sealed class SliceInfo
{
    public int Index
    {
        get;
    }

    public ChartPoint Point
    {
        get;
    }

    public string Label
    {
        get;
    }

    public double Value => Point.Y!.Value;

    public double Percentage
    {
        get;
    }

    public int Color
    {
        get;
    }

    public string ValueText
    {
        get;
    }

    public string PercentageText
    {
        get;
    }

    public string Tooltip => $"{Label}  ·  {ValueText}  ({PercentageText})";

    internal SliceInfo(int index, ChartPoint point, string label, double percentage,
        int color, string valueText, string percentageText)
    {
        Index = index;
        Point = point;
        Label = label;
        Percentage = percentage;
        Color = color;
        ValueText = valueText;
        PercentageText = percentageText;
    }
}

public enum PieLabelPosition
{
    Inside,
    Outside
}

public abstract class CircularSeries : SeriesBase
{
    private static readonly int[] DefaultColors =
    {
        0x315dd4, 0x008573, 0xeb9843, 0x8054bd, 0xd54b72, 0x3282a5, 0x8eaa42, 0xa45638
    };

    private double startAngle = -90;
    private bool showLabels = true;
    private PieLabelPosition labelPosition;
    private bool showLeaderLines = true;
    private IReadOnlyList<int> colors = Array.Empty<int>();
    private Func<double, string>? percentFormatter;

    public double StartAngle
    {
        get => startAngle;
        set => Set(ref startAngle, double.IsNaN(value) || double.IsInfinity(value)
            ? throw new ArgumentOutOfRangeException(nameof(value))
            : value);
    }

    public bool ShowLabels
    {
        get => showLabels;
        set => Set(ref showLabels, value);
    }

    public PieLabelPosition LabelPosition
    {
        get => labelPosition;
        set => Set(ref labelPosition, value);
    }

    public bool ShowLeaderLines
    {
        get => showLeaderLines;
        set => Set(ref showLeaderLines, value);
    }

    public IReadOnlyList<int> Colors
    {
        get => colors;
        set => Set(ref colors, value ?? throw new ArgumentNullException(nameof(value)));
    }

    public Func<double, string>? PercentageFormatter
    {
        get => percentFormatter;
        set => Set(ref percentFormatter, value);
    }

    public virtual double InnerRadiusRatio => 0;

    public virtual int GetSliceColor(int index, ChartPoint point) => Colors.Count > 0
        ? Colors[index % Colors.Count]
        : index == 0 && Color.HasValue
            ? Color.Value
            : DefaultColors[index % DefaultColors.Length];

    public virtual void DrawSlice(ICircularCanvas canvas, SliceGeometry geometry, SliceInfo slice, bool selected)
        => canvas.FillSector(geometry, slice.Color);

    public sealed override void Draw(SeriesContext context)
        => throw new NotSupportedException("Circular series use DrawSlice instead of Cartesian coordinates.");
}

public class PieSeries : CircularSeries
{
}

public class DoughnutSeries : CircularSeries
{
    private double holeRatio = .58;

    public double HoleRatio
    {
        get => holeRatio;
        set => Set(ref holeRatio, value > 0 && value < 1 ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    public override double InnerRadiusRatio => HoleRatio;
}