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
    internal IReadOnlyList<(double X, double Y)>? Outline
    {
        get;
    }

    internal SliceGeometry(double x, double y, double inner, double outer, double start, double sweep, double corner)
        : this(x, y, inner, outer, start, sweep)
    {
        if (corner > 0 && sweep > 0 && sweep < 360)
        {
            Outline = GaugeSeries.RoundedOutline(this, corner);
        }
    }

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
        Outline = null;
    }

    public (double X, double Y) At(double degrees, double radius)
    {
        var radians = degrees * Math.PI / 180;
        return (X + radius * Math.Cos(radians), Y + radius * Math.Sin(radians));
    }

    public bool Contains(double x, double y)
    {
        var dx = x - X;
        var dy = y - Y;
        var distance = dx * dx + dy * dy;
        if (distance < InnerRadius * InnerRadius - 1e-8 || distance > OuterRadius * OuterRadius + 1e-8)
        {
            return false;
        }

        if (SweepAngle >= 360)
        {
            return true;
        }

        var angle = (Math.Atan2(dy, dx) * 180 / Math.PI - StartAngle) % 360;
        if (angle < 0)
        {
            angle += 360;
        }
        // Snap floating-point noise on a shared ray to the following sector.
        if (360 - angle < 1e-10)
        {
            angle = 0;
        }

        if (angle >= SweepAngle - 1e-10)
        {
            return false;
        }
        if (Outline == null)
        {
            return true;
        }

        var inside = false;
        var a = Outline[Outline.Count - 1];
        foreach (var b in Outline)
        {
            if ((a.Y > y) != (b.Y > y) && x < a.X + (b.X - a.X) * (y - a.Y) / (b.Y - a.Y))
            {
                inside = !inside;
            }
            a = b;
        }
        return inside;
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

    public string Tooltip => ValueText.Length == 0 && PercentageText.Length == 0
        ? Label : $"{Label}  ·  {ValueText}  ({PercentageText})";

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

public enum PieHoverMode
{
    PushOut,
    Outline,
    None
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

    private double sweepAngle = 360;
    private double cornerRadius;
    private double explodeDistance;
    private double separatorWidth = 2;
    private int? separatorColor;

    [System.ComponentModel.DefaultValue(2d)]
    [System.ComponentModel.Description("Line width between adjacent pie or doughnut slices. Zero hides the lines.")]
    public double SeparatorWidth
    {
        get => separatorWidth;
        set => Set(ref separatorWidth, value >= 0 && !double.IsInfinity(value)
            ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    [System.ComponentModel.DefaultValue(null)]
    [System.ComponentModel.Description("RGB separator color. When unset, the chart background is used.")]
    public int? SeparatorColor
    {
        get => separatorColor;
        set => Set(ref separatorColor, value is < 0 or > 0xffffff
            ? throw new ArgumentOutOfRangeException(nameof(value)) : value);
    }

    private PieHoverMode hoverMode = PieHoverMode.PushOut;
    private double pushOutDistance = 10;

    [System.ComponentModel.Description("Hover effect for pie and doughnut slices.")]
    [System.ComponentModel.DefaultValue(PieHoverMode.PushOut)]
    public PieHoverMode HoverMode
    {
        get => hoverMode;
        set => Set(ref hoverMode, value is PieHoverMode.PushOut or PieHoverMode.Outline or PieHoverMode.None
            ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    [System.ComponentModel.Description("Radial hover offset in device-independent pixels, limited by the available space.")]
    [System.ComponentModel.DefaultValue(10d)]
    public double PushOutDistance
    {
        get => pushOutDistance;
        set => Set(ref pushOutDistance, value >= 0 && !double.IsInfinity(value)
            ? value : throw new ArgumentOutOfRangeException(nameof(value)));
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

    [System.ComponentModel.Description("Radial distance to offset slices from the center.")]
    public double ExplodeDistance
    {
        get => explodeDistance;
        set => Set(ref explodeDistance, value >= 0 && !double.IsInfinity(value)
            ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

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
    {
        if (canvas is ISeriesMotionCanvas scene)
        {
            scene.FillGauge(geometry, slice.Color, CornerRadius);
            return;
        }
        GaugeSeries.PaintArc(canvas, geometry, slice.Color, CornerRadius);
    }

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
