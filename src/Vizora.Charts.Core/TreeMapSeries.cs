using System;
using System.Collections.Generic;

namespace Vizora.Charts;

public enum TreeMapLayout
{
    Squarified,
    Horizontal,
    Vertical
}

public class TreeMapSeries : SeriesBase
{
    private TreeMapLayout layout;
    private bool drillDownEnabled = true;

    public TreeMapLayout Layout
    {
        get => layout;
        set => Set(ref layout, Enum.IsDefined(typeof(TreeMapLayout), value)
            ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    public bool DrillDownEnabled
    {
        get => drillDownEnabled;
        set => Set(ref drillDownEnabled, value);
    }

    private IReadOnlyList<int> colors = Array.Empty<int>();
    private double gap = 3;
    private double cornerRadius = 4;
    private bool showLabels = true;
    private bool showGroupLabels = true;
    private bool showValues = true;
    private bool showPercentages;

    public IReadOnlyList<int> Colors
    {
        get => colors;
        set => Set(ref colors, value ?? throw new ArgumentNullException(nameof(value)));
    }

    public double TileGap
    {
        get => gap;
        set => Set(ref gap, Distance(value));
    }

    public double CornerRadius
    {
        get => cornerRadius;
        set => Set(ref cornerRadius, Distance(value));
    }

    public bool ShowLabels
    {
        get => showLabels;
        set => Set(ref showLabels, value);
    }

    public bool ShowGroupLabels
    {
        get => showGroupLabels;
        set => Set(ref showGroupLabels, value);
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

    private static double Distance(double value) => value >= 0 && !double.IsInfinity(value)
        ? value : throw new ArgumentOutOfRangeException(nameof(value));

    public virtual int GroupColor(int index, ChartTheme theme)
    {
        var palette = Colors.Count == 0 ? theme.Palette : Colors;
        return index == 0 && Color.HasValue ? Color.Value : palette[index % palette.Count];
    }

    public virtual int TileColor(ChartPoint point, int groupColor, int index)
        => HeatMapSeries.Blend(groupColor, 0xffffff, .56 + index % 5 * .028);

    public virtual void DrawTile(IChartCanvas canvas, ChartPoint point, BarGeometry bounds, int color)
    {
        canvas.Fill(bounds.X, bounds.Y, bounds.Width, bounds.Height, bounds.Radius, color);
    }

    public sealed override void Draw(SeriesContext context)
        => throw new NotSupportedException("Treemap uses DrawTile.");
}
