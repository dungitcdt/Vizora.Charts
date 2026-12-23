using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public enum RadarGridShape
{
    Polygon,
    Circle
}

public class RadarSeries : SeriesBase
{
    private RadarGridShape gridShape;
    private MarkerType markerType;

    [System.ComponentModel.Description("The first radar series determines the shared grid shape.")]
    public RadarGridShape GridShape
    {
        get => gridShape;
        set => Set(ref gridShape, value);
    }

    public MarkerType MarkerType
    {
        get => markerType;
        set => Set(ref markerType, value);
    }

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

            MarkerPainter.Draw(canvas, p.X, p.Y, MarkerType, 9, color, theme.Background);
        }
    }
}
