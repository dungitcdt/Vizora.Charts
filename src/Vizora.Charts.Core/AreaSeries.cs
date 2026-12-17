using System;
using System.Collections.Generic;

namespace Vizora.Charts;

public class AreaSeries : LineSeries
{
    private byte opacity = 64;

    public byte FillOpacity
    {
        get => opacity;
        set => Set(ref opacity, value);
    }

    public override bool RequiresZero => true;
    public override int DrawOrder => -1;

    public override void Draw(SeriesContext context)
    {
        if (context.Canvas is not IPolygonCanvas canvas)
            throw new NotSupportedException("AreaSeries requires IPolygonCanvas.");

        var zero = context.Y(0);
        var vertices = new List<(double X, double Y)>();

        var previous = "";
        foreach (var p in Items)
        {
            if (!p.Y.HasValue)
            {
                Flush();
                continue;
            }

            var next = (X: context.X(p), Y: context.Y(p.Y.Value));
            var text = $"{context.FormatLabel(p)}  ·  {context.SeriesName}   {context.FormatValue(p.Y.Value)}";
            if (vertices.Count > 0 && FillOpacity > 0)
            {
                var a = vertices[vertices.Count - 1];
                var leftText = previous;
                context.RegisterRegion((x, y) =>
                {
                    if (a.X == next.X) return null;
                    var t = (x - a.X) / (next.X - a.X);
                    if (t < 0 || t > 1) return null;
                    var edge = a.Y + (next.Y - a.Y) * t;
                    if (y < Math.Min(edge, zero) || y > Math.Max(edge, zero)) return null;
                    return t <= .5 ? leftText : text;
                });
            }

            vertices.Add(next);
            previous = text;
        }

        Flush();
        base.Draw(context);
        return;

        void Flush()
        {
            if (vertices.Count >= 2)
            {
                vertices.Add((vertices[vertices.Count - 1].X, zero));
                vertices.Add((vertices[0].X, zero));
                canvas.FillPolygon(vertices.ToArray(), context.Color, FillOpacity);
            }

            vertices.Clear();
        }
    }
}