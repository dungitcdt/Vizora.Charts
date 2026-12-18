namespace Vizora.Charts;

internal static class MarkerPainter
{
    internal static void Draw(IChartCanvas canvas, double x, double y, MarkerType type,
        double size, int color, int background)
    {
        var r = size / 2;

        var width = size / 4;
        if (type == MarkerType.Plus)
        {
            canvas.Line(x - r, y, x + r, y, color, width);
            canvas.Line(x, y - r, x, y + r, color, width);
            return;
        }
        if (type == MarkerType.Cross)
        {
            canvas.Line(x - r, y - r, x + r, y + r, color, width);
            canvas.Line(x - r, y + r, x + r, y - r, color, width);
            return;
        }
        if (type is MarkerType.Diamond or MarkerType.Triangle)
        {
            var vertices = type == MarkerType.Diamond
                ? new[] { (x, y - r), (x + r, y), (x, y + r), (x - r, y) }
                : new[] { (x, y - r), (x + r, y + r), (x - r, y + r) };
            if (canvas is IPolygonCanvas polygons)
            {
                polygons.FillPolygon(vertices, color, 255);
            }
            else
            {
                for (var i = 0; i < vertices.Length; i++)
                {
                    var a = vertices[i];
                    var b = vertices[(i + 1) % vertices.Length];
                    canvas.Line(a.Item1, a.Item2, b.Item1, b.Item2, color, width);
                }
            }
            return;
        }

        canvas.Fill(x - r, y - r, size, size, type == MarkerType.Circle ? r : 0, color);
        var inner = size * 2 / 9;
        canvas.Fill(x - inner, y - inner, inner * 2, inner * 2,
            type == MarkerType.Circle ? inner : 0, background);
    }
}
