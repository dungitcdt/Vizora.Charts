using System;
using System.Collections.Generic;

namespace Vizora.Charts;

public enum FunnelShape
{
    Funnel,
    Pyramid
}

public class FunnelSeries : SeriesBase
{
    private FunnelShape shape;
    private double neckWidth;
    private double neckHeight;

    public FunnelShape Shape
    {
        get => shape;
        set => Set(ref shape, value);
    }

    [System.ComponentModel.Description("Funnel neck width ratio from 0 to 1. Set both ratios to zero to derive widths from the data.")]
    public double NeckWidth
    {
        get => neckWidth;
        set => Set(ref neckWidth, value >= 0 && value <= 1
            ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    [System.ComponentModel.Description("Funnel neck height ratio from 0 up to but excluding 1.")]
    public double NeckHeight
    {
        get => neckHeight;
        set => Set(ref neckHeight, value >= 0 && value < 1
            ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private double stageGap = 4;
    private bool showLabels = true;
    private bool showValues = true;
    private bool showPercentages = true;
    private IReadOnlyList<int> colors = Array.Empty<int>();

    public double StageGap
    {
        get => stageGap;
        set => Set(ref stageGap, value >= 0 && !double.IsInfinity(value)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    public bool ShowLabels
    {
        get => showLabels;
        set => Set(ref showLabels, value);
    }

    public bool ShowValues
    {
        get => showValues;
        set => Set(ref showValues, value);
    }

    public bool ShowPercentages
    {
        get => showPercentages;
        set => Set(ref showPercentages, value);
    }

    public IReadOnlyList<int> Colors
    {
        get => colors;
        set => Set(ref colors, value ?? throw new ArgumentNullException(nameof(value)));
    }

    public virtual int StageColor(int index, ChartTheme theme)
    {
        var palette = Colors.Count == 0 ? theme.Palette : Colors;
        return index == 0 && Color.HasValue ? Color.Value : palette[index % palette.Count];
    }

    public virtual void DrawStage(IPolygonCanvas canvas, ChartPoint point,
        IReadOnlyList<(double X, double Y)> outline, int color, byte opacity)
    {
        canvas.FillPolygon(outline, color, opacity);
    }

    public sealed override void Draw(SeriesContext context)
        => throw new NotSupportedException("Funnel uses DrawStage.");
}
