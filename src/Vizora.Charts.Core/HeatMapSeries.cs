using System;

namespace Vizora.Charts;

public class HeatMapSeries : SeriesBase
{
    private double? minimum, maximum;
    private double gap = 3;
    private double radius = 4;
    private int lowColor = 0xe0f6f4;
    private int middleColor = 0x20b5ad;
    private bool showValues = true;

    public double? Minimum
    {
        get => minimum;
        set => Set(ref minimum, Limit(value));
    }

    public double? Maximum
    {
        get => maximum;
        set => Set(ref maximum, Limit(value));
    }

    public int LowColor
    {
        get => lowColor;
        set => Set(ref lowColor, value);
    }

    public int MiddleColor
    {
        get => middleColor;
        set => Set(ref middleColor, value);
    }

    public int HighColor
    {
        get => Color ?? 0x183780;
        set => Color = value;
    }

    public double CellGap
    {
        get => gap;
        set => Set(ref gap, Distance(value));
    }

    public double CornerRadius
    {
        get => radius;
        set => Set(ref radius, Distance(value));
    }

    public bool ShowValues
    {
        get => showValues;
        set => Set(ref showValues, value);
    }

    private static double Distance(double value) => value >= 0 && !double.IsInfinity(value)
        ? value : throw new ArgumentOutOfRangeException(nameof(value));

    private static double? Limit(double? value) => value is double number &&
        (double.IsNaN(number) || double.IsInfinity(number))
        ? throw new ArgumentOutOfRangeException(nameof(value)) : value;

    internal static int Blend(int from, int to, double t)
    {
        int Channel(int shift) => (int)Math.Round(((from >> shift) & 255) * (1 - t) + ((to >> shift) & 255) * t);
        return Channel(16) << 16 | Channel(8) << 8 | Channel(0);
    }

    public virtual int CellColor(double value, double min, double max)
    {
        if (min == max)
        {
            return Minimum.HasValue ? LowColor : Maximum.HasValue ? HighColor : MiddleColor;
        }

        if (value <= min)
        {
            return LowColor;
        }

        if (value >= max)
        {
            return HighColor;
        }

        double fraction = double.IsInfinity(max - min)
            ? (value / 2 - min / 2) / (max / 2 - min / 2)
            : (value - min) / (max - min);
        return fraction < .5 ? Blend(LowColor, MiddleColor, fraction * 2)
            : Blend(MiddleColor, HighColor, fraction * 2 - 1);
    }

    public virtual void DrawCell(IChartCanvas canvas, ChartPoint point, BarGeometry bounds, int color)
    {
        canvas.Fill(bounds.X, bounds.Y, bounds.Width, bounds.Height, bounds.Radius, color);
    }

    public sealed override void Draw(SeriesContext context)
        => throw new NotSupportedException("HeatMap uses DrawCell.");
}
