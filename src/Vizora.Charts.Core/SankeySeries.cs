using System;
using System.Collections.Generic;

namespace Vizora.Charts;

public class SankeySeries : SeriesBase
{
    private double nodeWidth = 16;
    private double nodeGap = 24;
    private byte linkOpacity = 105;
    private bool showLabels = true;
    private bool showValues = true;
    private IReadOnlyList<int> colors = Array.Empty<int>();

    public double NodeWidth
    {
        get => nodeWidth;
        set => Set(ref nodeWidth, value > 0 && !double.IsInfinity(value)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    public double NodeGap
    {
        get => nodeGap;
        set => Set(ref nodeGap, value >= 0 && !double.IsInfinity(value)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    public byte LinkOpacity
    {
        get => linkOpacity;
        set => Set(ref linkOpacity, value);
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

    public IReadOnlyList<int> Colors
    {
        get => colors;
        set => Set(ref colors, value ?? throw new ArgumentNullException(nameof(value)));
    }

    public virtual int NodeColor(int index, ChartTheme theme)
    {
        var palette = Colors.Count == 0 ? theme.Palette : Colors;
        return index == 0 && Color.HasValue ? Color.Value : palette[index % palette.Count];
    }

    public virtual void DrawNode(IChartCanvas canvas, string name, BarGeometry bounds, int color)
    {
        canvas.Fill(bounds.X, bounds.Y, bounds.Width, bounds.Height, 2, color);
    }

    public virtual void DrawLink(IPolygonCanvas canvas, ChartPoint link,
        IReadOnlyList<(double X, double Y)> outline, int color, byte opacity)
    {
        canvas.FillPolygon(outline, color, opacity);
    }

    public sealed override void Draw(SeriesContext context)
        => throw new NotSupportedException("Sankey uses DrawNode and DrawLink.");
}