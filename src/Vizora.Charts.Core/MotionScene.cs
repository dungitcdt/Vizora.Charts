using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

// Optional drawing hooks shared by the desktop recorder and browser animation renderer.
internal interface ISeriesMotionCanvas
{
    double? BarOrigin
    {
        get; set;
    }

    void Begin(SeriesBase series, BarGeometry plot, double baseline);
    void End();
    void FillGauge(SliceGeometry sector, int color, double corner);
}

// Record one layout, including native text measurements. Frames only replay geometry.
// Nothing here owns a Graphics, DrawingContext, control or timer.
internal sealed class MotionScene : ISeriesMotionCanvas, IPolygonCanvas, ICircularCanvas, IClipCanvas, IChartFontCanvas, IChartTextDefaults, IRotatedTextCanvas
{
    private enum Kind
    {
        Line, Box, Polygon, Sector
    }

    private struct Shape
    {
        public Kind Kind;
        public double X, Y, A, B, C, D, Corner;
        public double? BarOrigin;
        public int Color;
        public (double X, double Y)[]? Vertices;

        public Shape Interpolate(Shape to, double t)
        {
            if (t >= 1)
            {
                return to;
            }

            if (t <= 0)
            {
                return this;
            }

            to.X = Mix(X, to.X);
            to.Y = Mix(Y, to.Y);
            to.A = Mix(A, to.A);
            to.B = Mix(B, to.B);
            to.C = Mix(C, to.C);
            to.D = Mix(D, to.D);
            if (Vertices != null && to.Vertices != null)
            {
                var points = new (double, double)[Vertices.Length];
                for (var i = 0; i < points.Length; i++)
                {
                    points[i] = (Mix(Vertices[i].X, to.Vertices[i].X), Mix(Vertices[i].Y, to.Vertices[i].Y));
                }

                to.Vertices = points;
            }

            return to;
            double Mix(double a, double b) => a + (b - a) * t;
        }

        public MovingEdges MovingFrom(Shape target)
        {
            if (Kind == Kind.Line)
            {
                return X == target.X && Y == target.Y && A == target.A && B == target.B
                    ? MovingEdges.None : MovingEdges.All;
            }
            var moving = MovingEdges.None;
            if (Math.Abs(X - target.X) > 1e-8)
            {
                moving |= MovingEdges.Left;
            }
            if (Math.Abs(Y - target.Y) > 1e-8)
            {
                moving |= MovingEdges.Top;
            }
            if (Math.Abs(X + A - (target.X + target.A)) > 1e-8)
            {
                moving |= MovingEdges.Right;
            }
            if (Math.Abs(Y + B - (target.Y + target.B)) > 1e-8)
            {
                moving |= MovingEdges.Bottom;
            }
            return moving;
        }

        public void Draw(IHoverCanvas canvas)
        {
            switch (Kind)
            {
                case Kind.Line:
                    canvas.Line(X, Y, A, B, Color, C);
                    break;
                case Kind.Box:
                    if (A > 0 && B > 0)
                    {
                        canvas.Fill(X, Y, A, B, Math.Min(C, Math.Min(A, B) / 2), Color);
                    }

                    break;
                case Kind.Polygon:
                    ((IPolygonCanvas)canvas).FillPolygon(Vertices!, Color, (byte)C);
                    break;
                case Kind.Sector:
                    if (D > .000001)
                    {
                        GaugeSeries.PaintArc(canvas, new SliceGeometry(X, Y, A, B, C, D), Color, Corner);
                    }
                    break;
            }
        }
    }

    private sealed class Track
    {
        public readonly List<Shape> Target = new();
        private Shape[]? source;
        private List<(int Index, Action<IHoverCanvas> Paint)>? labels;

        public void AddLabel(Action<IHoverCanvas> paint)
        {
            labels ??= new List<(int, Action<IHoverCanvas>)>();
            labels.Add((Target.Count, paint));
        }
        private readonly Type type;
        private readonly bool horizontal, bars, scatter, circular, radar;
        private readonly double baseline;
        private readonly double sweepAngle;
        private readonly BarGeometry plot;
        private double revealFrom;
        private bool Reveal => !bars && !scatter && !circular && !radar;

        public Track(SeriesBase series, BarGeometry plot, double baseline)
        {
            type = series.GetType();
            horizontal = series.IsHorizontal;
            bars = series.UsesColumnSlot && series is not CandlestickSeries and not WaterfallSeries;
            scatter = series is ScatterSeries or TreeMapSeries;
            radar = series is RadarSeries;
            circular = series is CircularSeries;
            sweepAngle = (series as CircularSeries)?.SweepAngle ?? 360;
            this.plot = plot;
            this.baseline = baseline;
        }

        public bool SameType(Track other) => other.type == type && other.horizontal == horizontal;

        // Use the last displayed frame as the starting point when updates arrive in a burst.
        public void ContinueFrom(Track previous, double progress)
        {
            if (Target.Count != previous.Target.Count)
            {
                return;
            }

            for (var i = 0; i < Target.Count; i++)
            {
                if (Target[i].Kind != previous.Target[i].Kind || Target[i].Vertices?.Length != previous.Target[i].Vertices?.Length)
                {
                    return;
                }
            }

            source = new Shape[Target.Count];
            for (var i = 0; i < source.Length; i++)
            {
                source[i] = previous.At(i, progress);
            }

            revealFrom = previous.Revealed(progress);
        }

        private double Revealed(double t) => revealFrom + (1 - revealFrom) * t;

        private Shape At(int index, double t)
        {
            var item = Target[index];
            if (t >= 1)
            {
                return item;
            }

            if (source != null)
            {
                var frame = source[index].Interpolate(item, t);
                if (typeof(HeatMapSeries).IsAssignableFrom(type) || typeof(TreeMapSeries).IsAssignableFrom(type))
                {
                    frame.Color = HeatMapSeries.Blend(source[index].Color, item.Color, t);
                }

                return frame;
            }
            if (radar)
            {
                var cx = plot.X + plot.Width / 2;
                var cy = plot.Y + plot.Height / 2;
                if (item.Kind == Kind.Polygon)
                {
                    var vertices = item.Vertices!;
                    var points = new (double, double)[vertices.Length];
                    for (var i = 0; i < points.Length; i++)
                    {
                        points[i] = (cx + (vertices[i].X - cx) * t, cy + (vertices[i].Y - cy) * t);
                    }

                    item.Vertices = points;
                }
                else
                {
                    item.X = cx + (item.X - cx) * t;
                    item.Y = cy + (item.Y - cy) * t;
                    if (item.Kind == Kind.Line)
                    {
                        item.A = cx + (item.A - cx) * t;
                        item.B = cy + (item.B - cy) * t;
                    }
                    else if (item.Kind == Kind.Box)
                    {
                        item.A *= t;
                        item.B *= t;
                        item.C *= t;
                    }
                }
            }
            else if (item.Kind == Kind.Sector && typeof(GaugeSeries).IsAssignableFrom(type))
            {
                item.D *= t;
            }
            else if (item.Kind == Kind.Sector)
            {
                // Sweep clockwise from the configured start angle, preserving all shared edges.
                var sweep = sweepAngle * t;
                var start = Math.Min(item.C - baseline, sweep);
                var end = Math.Min(item.C + item.D - baseline, sweep);
                item.C = baseline + start;
                item.D = Math.Max(0, end - start);
            }
            else if (item.Kind == Kind.Box && bars)
            {
                var origin = item.BarOrigin ?? baseline;
                if (horizontal)
                {
                    item.X = origin + (item.X - origin) * t;
                    item.A *= t;
                }
                else
                {
                    item.Y = origin + (item.Y - origin) * t;
                    item.B *= t;
                }
            }
            else if (item.Kind == Kind.Box && scatter)
            {
                item.X += item.A * (1 - t) / 2;
                item.Y += item.B * (1 - t) / 2;
                item.A *= t;
                item.B *= t;
                item.C *= t;
            }

            return item;
        }

        public void Draw(IHoverCanvas canvas, double t)
        {
            if (t >= 1)
            {
                source = null;
            }

            var fraction = Revealed(t);
            var clip = Reveal && fraction < 1;
            if (clip && fraction <= 0)
            {
                return;
            }

            if (clip)
            {
                var funnel = typeof(FunnelSeries).IsAssignableFrom(type);
                canvas.PushClip(plot.X - 12, plot.Y - 12,
                    (plot.Width + 24) * (funnel ? 1 : fraction),
                    (plot.Height + 24) * (funnel ? fraction : 1));
            }
            var pixels = (canvas as IPixelCanvas)?.Pixels;
            var smooth = pixels?.SmoothLines ?? false;
            if (pixels != null)
            {
                pixels.SmoothLines = smooth || typeof(LineSeries).IsAssignableFrom(type);
            }
            try
            {
                var next = 0;
                for (var i = 0; i <= Target.Count; i++)
                {
                    if (labels != null && next < labels.Count && labels[next].Index == i)
                    {
                        canvas.Opacity = LabelOpacity(t);
                        try
                        {
                            while (next < labels.Count && labels[next].Index == i)
                            {
                                labels[next++].Paint(canvas);
                            }
                        }
                        finally
                        {
                            canvas.Opacity = 1;
                        }
                    }

                    if (i < Target.Count)
                    {
                        var shape = At(i, t);
                        if (pixels != null && t < 1 && pixels.Mode == PixelSnappingMode.Auto &&
                            shape.Kind is Kind.Box or Kind.Line)
                        {
                            pixels.Moving = shape.MovingFrom(Target[i]);
                            shape.Draw(canvas);
                            pixels.Moving = MovingEdges.None;
                        }
                        else
                        {
                            shape.Draw(canvas);
                        }
                    }
                }
            }
            finally
            {
                if (pixels != null)
                {
                    pixels.Moving = MovingEdges.None;
                    pixels.SmoothLines = smooth;
                }
                if (clip)
                {
                    canvas.PopClip();
                }
            }
        }
    }

    private IChartCanvas? measuring;
    private readonly List<Action<IHoverCanvas>> before = new(), after = new();
    private readonly List<Track> tracks = new();
    private Track? active;
    public double? BarOrigin
    {
        get; set;
    }
    private bool fadeLabels;
    private bool styledLabels;
    private double progress;
    private List<Action<IHoverCanvas>> Static => tracks.Count == 0 ? before : after;
    internal bool HasData => tracks.Any(t => t.Target.Count != 0);

    internal MotionScene(ChartRenderer renderer, IHoverCanvas canvas, ChartModel model, double width, double height)
    {
        measuring = canvas;
        renderer.Draw(this, model, width, height);
        measuring = null;
    }

    public void Begin(SeriesBase series, BarGeometry plot, double baseline)
    {
        fadeLabels |= series.DataLabel.Visible || series is CircularSeries or SankeySeries or HeatMapSeries or TreeMapSeries
            or WaterfallSeries or FunnelSeries or ColumnSeries { RangeLabels: not RangeLabelMode.None };
        styledLabels = series.LabelStyleProvider != null;
        active = new Track(series, plot, baseline);
        tracks.Add(active);
    }

    public void End() => active = null;
    internal bool Matches(MotionScene previous) => tracks.Count == previous.tracks.Count && tracks.Select((track, i) => track.SameType(previous.tracks[i])).All(same => same);

    internal void ContinueFrom(MotionScene previous)
    {
        for (var i = 0; i < tracks.Count; i++)
        {
            tracks[i].ContinueFrom(previous.tracks[i], previous.progress);
        }
    }

    internal void Paint(IHoverCanvas canvas, double t)
    {
        progress = t;
        foreach (var op in before)
        {
            op(canvas);
        }

        foreach (var track in tracks)
        {
            track.Draw(canvas, t);
        }

        if (fadeLabels)
        {
            canvas.Opacity = LabelOpacity(t);
        }
        try
        {
            foreach (var op in after)
            {
                op(canvas);
            }
        }
        finally
        {
            canvas.Opacity = 1;
        }
    }

    private void Add(Shape item)
    {
        if (active == null)
        {
            Static.Add(c => item.Draw(c));
        }
        else
        {
            active.Target.Add(item);
        }
    }

    public double FontSize => (measuring as IChartTextDefaults)?.FontSize ?? 12;
    public bool Bold => (measuring as IChartTextDefaults)?.Bold ?? false;

    public string FontFamily
    {
        get => (measuring as IChartFontCanvas)?.FontFamily ?? "Segoe UI";
        set
        {
            if (measuring is IChartFontCanvas native)
            {
                native.FontFamily = value;
            }

            Static.Add(c =>
            {
                if (c is IChartFontCanvas font)
                {
                    font.FontFamily = value;
                }
            });
        }
    }

    public bool Italic
    {
        get => (measuring as IChartFontCanvas)?.Italic ?? false;
        set
        {
            if (measuring is IChartFontCanvas native)
            {
                native.Italic = value;
            }

            Static.Add(c =>
            {
                if (c is IChartFontCanvas font)
                {
                    font.Italic = value;
                }
            });
        }
    }

    public double Measure(string text, double size, bool bold) => measuring!.Measure(text, size, bold);

    private static double LabelOpacity(double t) => Math.Max(0, (t - .72) / .28);

    // Preserve the order of shapes, backgrounds and text without treating labels as data shapes.
    internal void AddLabel(Action<IHoverCanvas> paint)
    {
        if (active != null && styledLabels)
        {
            active.AddLabel(paint);
        }
        else
        {
            Static.Add(paint);
        }
    }

    internal void LabelBackground(double x, double y, double width, double size, int color, double angle, double padding, double radius)
    {
        AddLabel(c => SeriesBase.PaintLabelBackground(c, x, y, width, size, color, angle, padding, radius));
    }

    public void Text(string text, double x, double y, double size, int color, bool bold)
        => AddLabel(c => c.Text(text, x, y, size, color, bold));

    public void Line(double x, double y, double x2, double y2, int color, double width)
        => Add(new Shape { Kind = Kind.Line, X = x, Y = y, A = x2, B = y2, C = width, Color = color });

    public void Fill(double x, double y, double width, double height, double radius, int color)
        => Add(new Shape
        {
            Kind = Kind.Box,
            X = x,
            Y = y,
            A = width,
            B = height,
            C = radius,
            Color = color,
            BarOrigin = this.BarOrigin
        });

    public void RotatedText(string text, double x, double y, double angle, double size, int color, bool bold)
    {
        Static.Add(c =>
        {
            if (c is IRotatedTextCanvas rotated)
            {
                rotated.RotatedText(text, x, y, angle, size, color, bold);
            }
            else
            {
                c.Text(text, x, y, size, color, bold);
            }
        });
    }

    public void FillSector(SliceGeometry sector, int color)
        => FillGauge(sector, color, 0);

    public void FillGauge(SliceGeometry sector, int color, double corner)
        => Add(new Shape
        {
            Kind = Kind.Sector,
            X = sector.X,
            Y = sector.Y,
            A = sector.InnerRadius,
            B = sector.OuterRadius,
            C = sector.StartAngle,
            D = sector.SweepAngle,
            Color = color,
            Corner = corner
        });

    public void FillPolygon(IReadOnlyList<(double X, double Y)> vertices, int color, byte opacity)
        => Add(new Shape { Kind = Kind.Polygon, Vertices = vertices.ToArray(), Color = color, C = opacity });

    public void PushClip(double x, double y, double width, double height)
        => Static.Add(c => c.PushClip(x, y, width, height));

    public void PopClip() => Static.Add(c => c.PopClip());
}
