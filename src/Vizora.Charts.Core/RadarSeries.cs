using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public class RadarSeries : SeriesBase
{
    private byte fillOpacity = 48;
    private double strokeWidth = 2;
    private bool showMarkers = true;

    public byte FillOpacity
    {
        get => fillOpacity;
        set => Set(ref fillOpacity, value);
    }

    public bool ShowMarkers
    {
        get => showMarkers;
        set => Set(ref showMarkers, value);
    }

    public double StrokeWidth
    {
        get => strokeWidth;
        set => Set(ref strokeWidth, value > 0 && !double.IsInfinity(value)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    public sealed override void Draw(SeriesContext context)
        => throw new NotSupportedException("Radar series use DrawRadar instead of Cartesian coordinates.");

    // The first vertex points up. A null vertex breaks both adjoining edges.
    public virtual void DrawRadar(IChartCanvas canvas, IReadOnlyList<(double X, double Y)?> vertices,
        int color, ChartTheme theme)
    {
        if (FillOpacity > 0 && canvas is IPolygonCanvas polygon && vertices.All(p => p.HasValue))
        {
            polygon.FillPolygon(vertices.Select(p => p.GetValueOrDefault()).ToArray(), color, FillOpacity);
        }

        for (var i = 0; i < vertices.Count; i++)
        {
            if (vertices[i] is { } a && vertices[(i + 1) % vertices.Count] is { } b)
            {
                canvas.Line(a.X, a.Y, b.X, b.Y, color, StrokeWidth);
            }
        }

        if (!ShowMarkers)
        {
            return;
        }

        foreach (var point in vertices)
        {
            if (point is not { } p)
            {
                continue;
            }

            canvas.Fill(p.X - 4.5, p.Y - 4.5, 9, 9, 4.5, color);
            canvas.Fill(p.X - 2, p.Y - 2, 4, 4, 2, theme.Background);
        }
    }
}