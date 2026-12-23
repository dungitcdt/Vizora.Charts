using System;
using System.Collections.Generic;

namespace Vizora.Charts;

public sealed class ChartTheme
{
    public static ChartTheme Light
    {
        get;
    } = new(0xffffff, 0x172d47, 0x536981, 0xe2e9f1, 0x9fb2c7, 0xeaf1fd,
        0x3464da, 0x009681, 0xe57936, 0x834ec1, 0xc6476a);

    public static ChartTheme Dark
    {
        get;
    } = new(0x142033, 0xf1f5ff, 0xb7c7de, 0x30425d, 0x728aac, 0x294566,
        0x679dff, 0x36d5b0, 0xffae61, 0xb9a0ff, 0xf97b9b);

    public int Background
    {
        get;
    }
    public int Foreground
    {
        get;
    }
    public int Muted
    {
        get;
    }
    public int Grid
    {
        get;
    }
    public int Baseline
    {
        get;
    }
    public int Highlight
    {
        get;
    }
    public IReadOnlyList<int> Palette
    {
        get;
    }

    public ChartTheme(int background, int foreground, int muted, int grid, int baseline, int highlight, params int[] palette)
    {
        if (palette == null || palette.Length == 0)
        {
            throw new ArgumentException("Provide a series palette.", nameof(palette));
        }

        Background = background;
        Foreground = foreground;
        Muted = muted;
        Grid = grid;
        Baseline = baseline;
        Highlight = highlight;
        Palette = Array.AsReadOnly((int[])palette.Clone());
    }
}

public interface IClipCanvas : IChartCanvas
{
    void PushClip(double x, double y, double width, double height);
    void PopClip();
}