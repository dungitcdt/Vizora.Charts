using System;
using System.Linq;

namespace Vizora.Charts;

public sealed partial class ChartRenderer
{
    private static void DrawLeaderLine(IChartCanvas canvas, (double X, double Y) anchor,
        (double X, double Y) elbow, double edge, double y, int color)
    {
        if (canvas is MotionScene scene)
        {
            // Apply the exception on the raster canvas when the frame is replayed.
            scene.AddLabel(c => DrawLeaderLine(c, anchor, elbow, edge, y, color));
            return;
        }

        // Snapping only the horizontal segment would move its end away from the elbow.
        var pixels = (canvas as IPixelCanvas)?.Pixels;
        var smooth = pixels?.SmoothLines ?? false;
        if (pixels != null)
        {
            pixels.SmoothLines = true;
        }

        try
        {
            canvas.Line(anchor.X, anchor.Y, elbow.X, elbow.Y, color, 1);
            canvas.Line(elbow.X, elbow.Y, edge, y, color, 1);
        }
        finally
        {
            if (pixels != null)
            {
                pixels.SmoothLines = smooth;
            }
        }
    }

    private void DrawOutsideLabels(IChartCanvas canvas, CircularSeries series, BarGeometry bounds, double radius,
        double size, bool showLines)
    {
        var cx = bounds.X + bounds.Width / 2;
        var height = Math.Ceiling(size * 1.5);
        var capacity = Math.Max(1, (int)(bounds.Height / height));
        var extra = Math.Max(0, pushOut - 12);
        var available = bounds.Width / 2 - radius - 32 - extra;
        var labels = slices.Select(slice =>
        {
            var shape = slice.Shape;
            var angle = shape.StartAngle + shape.SweepAngle / 2;
            var anchor = shape.At(angle, shape.OuterRadius);
            var elbow = shape.At(angle, shape.OuterRadius + 14 + extra);
            return (anchor, elbow, slice.Info);
        });

        // Keep the order along each edge. Reserve space for every remaining label.
        foreach (var side in labels.GroupBy(label => label.anchor.X >= cx ? 1 : -1))
        {
            var ordered = side.OrderByDescending(item => item.Info.Percentage)
               .Take(capacity)
               .OrderBy(item => item.elbow.Y)
               .ToArray();

            var next = bounds.Y + height / 2;
            var edge = cx + side.Key * (radius + 23 + extra);

            for (var i = 0; i < ordered.Length; i++)
            {
                var item = ordered[i];
                var last = bounds.Y + bounds.Height - height * (ordered.Length - i - .5);
                var y = Math.Min(last, Math.Max(next, item.elbow.Y));
                next = y + height;

                if (showLines)
                {
                    DrawLeaderLine(canvas, item.anchor, item.elbow, edge, y, item.Info.Color);
                }

                var text = Fit(canvas, item.Info.PercentageText, available, size, true);
                var width = canvas.Measure(text, size, true);
                var x = side.Key > 0 ? edge + 4 : edge - 4 - width;
                series.DrawLabel(canvas, item.Info.Point, text, x, y - size * .7, size, Ink, true);
            }
        }
    }
}
