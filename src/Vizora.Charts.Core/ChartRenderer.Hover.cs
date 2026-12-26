using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Vizora.Charts.WinForms")]
[assembly: InternalsVisibleTo("Vizora.Charts.Wpf")]
[assembly: InternalsVisibleTo("Vizora.Charts.Tests")]

namespace Vizora.Charts;

internal interface IHoverCanvas : ICircularCanvas, IClipCanvas
{
    double Opacity
    {
        set;
    }
}

public sealed partial class ChartRenderer
{
    // Only the overlay changes during a transition. Hit regions keep their original geometry.
    private sealed class Highlight
    {
        internal readonly object Key;
        internal readonly Action<IHoverCanvas, double> Paint;
        internal double Strength;

        internal Highlight(object key, Action<IHoverCanvas, double> paint)
        {
            Key = key;
            Paint = paint;
        }
    }

    private Highlight? incoming, outgoing;
    private double started, duration, from, fadeFrom;
    internal static double Now => Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency;
    internal bool Animating
    {
        get; private set;
    }
    internal bool HasHighlight => incoming != null || outgoing != null || cursor.HasValue;

    internal void ResetHover()
    {
        cursor = null;
        incoming = outgoing = null;
        Animating = false;
    }

    internal void AdvanceHover(double now)
    {
        if (!Animating)
        {
            return;
        }

        var t = duration <= 0 ? 1 : Math.Min(1, Math.Max(0, (now - started) / duration));
        var rest = (1 - t) * (1 - t) * (1 - t);
        if (incoming != null)
        {
            incoming.Strength = 1 - (1 - from) * rest;
        }

        if (outgoing != null)
        {
            outgoing.Strength = fadeFrom * rest;
        }

        if (t >= 1)
        {
            outgoing = null;
            Animating = false;
        }
    }

    private void Transition(Highlight? next, double now, int milliseconds)
    {
        if (incoming?.Key == next?.Key)
        {
            return;
        }

        AdvanceHover(now);
        if (outgoing != null && next?.Key == outgoing.Key)
        {
            next = outgoing;
        }

        if (incoming != null)
        {
            outgoing = incoming;
        }
        else if (next == outgoing)
        {
            outgoing = null;
        }

        incoming = next;
        from = incoming?.Strength ?? 0;
        fadeFrom = outgoing?.Strength ?? 0;
        started = now;
        duration = milliseconds;
        Animating = true;
        AdvanceHover(now);
    }

    internal void LeaveHover(double now, int milliseconds)
    {
        cursor = null;
        Transition(null, now, milliseconds);
    }

    internal string? HoverAt(double x, double y, double now, int milliseconds)
    {
        TrackCrosshair(x, y);
        if (!dragging)
        {
            foreach (var slice in slices)
            {
                if (!ContainsSlice(slice.Shape, slice.Info, x, y) && slice.Row?.Contains(x, y) != true)
                {
                    continue;
                }

                if (currentSeries is { HoverMode: PieHoverMode.None } and not GaugeSeries)
                {
                    LeaveHover(now, milliseconds);
                    return slice.Info.Tooltip;
                }

                if (incoming?.Key != slice.Info)
                {
                    Transition(new Highlight(slice.Info, (c, t) => DrawSliceHover(c, slice.Shape, slice.Row, slice.Info, t)), now, milliseconds);
                }

                return slice.Info.Tooltip;
            }

            if (InPlot(x, y))
            {
                var hit = ResolveHit(x, y, out var text);
                if (hit != null)
                {
                    if (incoming?.Key != hit)
                    {
                        var index = cachedModel!.CurrentSeries.IndexOfSeries(hit.Series);
                        var color = Color(hit.Series, Math.Max(0, index));
                        if (hit.Series is CandlestickSeries candles && hit.Point is ChartPoint point)
                        {
                            color = point.Close >= point.Open ? candles.RisingColor : candles.FallingColor;
                        }
                        else if (hit.Series is WaterfallSeries waterfall && hit.Point is ChartPoint step)
                        {
                            color = waterfall.StepColor(step, color);
                        }

                        if (hit.Point is ChartPoint dataPoint)
                        {
                            color = hit.Series.GetPointColor(dataPoint, color);
                        }

                        Transition(new Highlight(hit, (c, t) => DrawPointHover(c, hit, color, t)), now, milliseconds);
                    }

                    return SharedText(x, y) ?? text;
                }

                Transition(null, now, milliseconds);
                return SharedText(x, y) ?? text;
            }
        }

        LeaveHover(now, milliseconds);
        return null;
    }

    internal void DrawHover(IHoverCanvas canvas)
    {
        PixelSnapper.Configure(canvas, cachedModel);
        if (cursor is { } at)
        {
            canvas.Line(plot.X, at.Y, plot.X + plot.Width, at.Y, Muted, 1);
            canvas.Line(at.X, plot.Y, at.X, plot.Y + plot.Height, Muted, 1);
        }
        if (!HasHighlight)
        {
            return;
        }

        var clip = plot.Width > 0;
        if (clip)
        {
            canvas.PushClip(plot.X - margin, plot.Y - TopMargin, plot.Width + 2 * margin, plot.Height + BottomMargin + TopMargin);
        }

        try
        {
            if (outgoing?.Strength > .001)
            {
                outgoing.Paint(canvas, outgoing.Strength);
            }

            if (incoming?.Strength > .001)
            {
                incoming.Paint(canvas, incoming.Strength);
            }
        }
        finally
        {
            canvas.Opacity = 1;
            if (clip)
            {
                canvas.PopClip();
            }
        }
    }

    private void DrawPointHover(IHoverCanvas canvas, Hit hit, int color, double t)
    {
        if (hit.Highlight != null)
        {
            hit.Highlight(canvas, t);
            return;
        }

        var b = hit.Bounds;
        if (hit.Series.UsesColumnSlot || hit.Series is HeatMapSeries or TreeMapSeries)
        {
            var extra = 3 * t;
            canvas.Opacity = .23 * t;
            var pixels = (canvas as IPixelCanvas)?.Pixels;
            if (pixels != null && t < 1)
            {
                pixels.Moving = MovingEdges.All;
            }
            canvas.Fill(b.X - extra, b.Y - extra, b.Width + 2 * extra, b.Height + 2 * extra, b.Radius + extra, color);
            if (pixels != null)
            {
                pixels.Moving = MovingEdges.None;
            }
            canvas.Opacity = .25 * t;
            canvas.Fill(b.X, b.Y, b.Width, b.Height, b.Radius, 0xffffff);
            return;
        }

        var x = hit.X;
        var y = hit.Y;
        var scatter = hit.Series is ScatterSeries;
        var radius = scatter ? b.Radius : 4.5;
        if (!scatter)
        {
            canvas.Opacity = .34 * t;
            canvas.Line(x, y + (plot.Y - y) * t, x, y + (plot.Y + plot.Height - y) * t, color, 1);
        }

        Circle(radius + 9 * t, color, .24 * t);
        if (!Matches(hit))
        {
            Circle(radius + 2 * t, color, t);
            Circle(scatter ? radius : 2 + t, scatter ? 0xffffff : theme.Background, scatter ? .2 * t : t);
        }

        return;

        void Circle(double r, int fill, double opacity)
        {
            canvas.Opacity = opacity;
            canvas.Fill(x - r, y - r, 2 * r, 2 * r, r, fill);
        }
    }

    private bool ContainsSlice(SliceGeometry g, SliceInfo info, double x, double y)
    {
        // The original target stays active even when the slice moves away from the pointer.
        if (g.Contains(x, y))
        {
            return true;
        }

        if (pushOut <= 0 || incoming?.Key != info)
        {
            return false;
        }

        var offset = SliceOffset(g, incoming.Strength);
        return g.Contains(x - offset.X, y - offset.Y);
    }

    private (double X, double Y) SliceOffset(SliceGeometry g, double strength)
    {
        var angle = (g.StartAngle + g.SweepAngle / 2) * Math.PI / 180;
        var distance = pushOut * strength;
        return (distance * Math.Cos(angle), distance * Math.Sin(angle));
    }

    private void DrawSliceHover(IHoverCanvas canvas, SliceGeometry g, BarGeometry? row, SliceInfo info, double t)
    {
        canvas.Opacity = .16 * t;
        if (row.HasValue)
        {
            var r = row.Value;
            canvas.Fill(r.X, r.Y, r.Width, r.Height, 5, info.Color);
        }

        if (currentSeries is { HoverMode: PieHoverMode.PushOut } series && series is not GaugeSeries)
        {
            if (pushOut <= 0)
            {
                return;
            }

            var (dx, dy) = SliceOffset(g, t);
            if (canvas is IPieLayerCanvas layers)
            {
                layers.PushOut(info.Index, dx, dy);
                return;
            }

            // Native controls retain a static base layer below the hover canvas.
            canvas.Opacity = 1;
            GaugeSeries.PaintArc(canvas, g, theme.Background, series.CornerRadius);
            var moved = new SliceGeometry(g.X + dx, g.Y + dy, g.InnerRadius, g.OuterRadius,
                g.StartAngle, g.SweepAngle, canvas is IPolygonCanvas ? series.CornerRadius : 0);
            series.DrawSlice(canvas, moved, info, info == SelectedSlice);
            if (series.ShowLabels && series.LabelPosition == PieLabelPosition.Inside)
            {
                DrawPercentage(canvas, series, moved, info);
            }

            return;
        }

        if (g.Outline != null && canvas is IPolygonCanvas layer)
        {
            layer.FillPolygon(g.Outline, 0xffffff, 255);
        }
        else
        {
            canvas.FillSector(g, 0xffffff);
        }
        canvas.Opacity = t;
        canvas.FillSector(new SliceGeometry(g.X, g.Y, g.OuterRadius - .5, g.OuterRadius + 5 * t,
            g.StartAngle, g.SweepAngle), info.Color);
    }
}
