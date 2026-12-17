using System;
using System.Collections.Generic;

namespace Vizora.Charts;

// Coordinates are device-independent pixels. Colors use 0xRRGGBB.
public interface IChartCanvas
{
    double Measure(string text, double size, bool bold = false);
    void Text(string text, double x, double y, double size, int color, bool bold = false);
    void Line(double x1, double y1, double x2, double y2, int color, double width);
    void Fill(double x, double y, double width, double height, double radius, int color);
}

// Optional capability. Existing canvases for line and column charts remain valid.
public interface IPolygonCanvas : IChartCanvas
{
    void FillPolygon(IReadOnlyList<(double X, double Y)> vertices, int color, byte opacity);
}

public readonly struct BarGeometry
{
    public readonly double X, Y, Width, Height, Radius;

    public BarGeometry(double x, double y, double width, double height, double radius = 0)
    {
        X = x;
        Y = y;
        Width = width;
        Height = height;
        Radius = Math.Max(0, Math.Min(radius, Math.Min(width, height) / 2));
    }

    public bool Contains(double x, double y)
    {
        var dx = Math.Max(0, Math.Abs(x - X - Width / 2) - Width / 2 + Radius);
        var dy = Math.Max(0, Math.Abs(y - Y - Height / 2) - Height / 2 + Radius);
        return dx * dx + dy * dy <= Radius * Radius;
    }
}

public sealed class SeriesContext
{
    public IChartCanvas Canvas { get; }
    public int Color { get; }
    public Func<ChartPoint, double> X { get; }
    public Func<double, double> Y { get; }
    public double SlotWidth { get; }
    public double Offset { get; }
    public IReadOnlyList<BarSegment> Bars { get; }
    public double MaximumSize { get; }
    public Action<ChartPoint, BarGeometry> RegisterHit { get; }
    public Action<ChartPoint, BarGeometry, string?> RegisterPoint { get; }
    public BarGeometry Plot { get; }
    public ChartTheme Theme { get; }
    public Func<ChartPoint, string> FormatLabel { get; }
    public Func<double, string> FormatValue { get; }

    public string SeriesName { get; }

    // A region returns null outside its shape. Later registrations have priority.
    public Action<Func<double, double, string?>> RegisterRegion { get; }

    internal SeriesContext(IChartCanvas canvas, int color, Func<ChartPoint, double> x,
        Func<double, double> y, double width, double offset, string name,
        Func<ChartPoint, string> label, Func<double, string> value, Action<Func<double, double, string?>> register,
        IReadOnlyList<BarSegment> bars, double maximumSize, BarGeometry plot, ChartTheme theme,
        Action<ChartPoint, BarGeometry, Func<double, double, string?>> pointHit)
    {
        Canvas = canvas;
        Color = color;
        X = x;
        Y = y;
        SlotWidth = width;
        Offset = offset;
        SeriesName = name;
        Bars = bars;
        MaximumSize = maximumSize;
        FormatLabel = label;
        FormatValue = value;
        RegisterRegion = register;
        Plot = plot;
        Theme = theme;
        RegisterHit = (point, bounds) => RegisterPoint!(point, bounds, null);
        RegisterPoint = (point, bounds, text) => pointHit(point, bounds, (px, py) =>
            point.Y.HasValue && bounds.Contains(px, py)
                ? text ?? $"{label(point)}  ·  {name}   {value(point.Y.Value)}"
                : null);
    }
}

public abstract class SeriesBase : ObservableObject
{
    private string name = "";
    private int? color;
    private ValueAxis axis;

    public ValueAxis Axis
    {
        get => axis;
        set => Set(ref axis, value);
    }

    private IReadOnlyList<ChartPoint> items = Array.Empty<ChartPoint>();

    public string Name
    {
        get => name;
        set => Set(ref name, value);
    }

    public int? Color
    {
        get => color;
        set => Set(ref color, value);
    }

    public IReadOnlyList<ChartPoint> Items
    {
        get => items;
        set => Set(ref items, value ?? throw new ArgumentNullException(nameof(value)));
    }

    public virtual bool RequiresZero => false;
    public virtual bool UsesColumnSlot => false;
    public virtual bool IsHorizontal => false;
    public virtual double MarkerPadding => 0;
    public virtual bool UsesPointSize => false;
    public virtual int DrawOrder => UsesColumnSlot ? 0 : 1;
    public abstract void Draw(SeriesContext context);
}

public class ColumnSeries : SeriesBase
{
    private StackMode stacking;
    private string group = "";

    public StackMode Stacking
    {
        get => stacking;
        set => Set(ref stacking, value);
    }

    public string StackGroup
    {
        get => group;
        set => Set(ref group, value ?? "");
    }

    public override bool RequiresZero => true;
    public override bool UsesColumnSlot => true;
    protected virtual BarGeometry CreateBarGeometry(BarGeometry bounds) => bounds;

    public override void Draw(SeriesContext context)
    {
        var width = context.SlotWidth * .88;
        foreach (var segment in context.Bars)
        {
            var point = segment.Point;
            double start = context.Y(segment.Start), end = context.Y(segment.End);
            double pos = Math.Min(start, end), length = Math.Abs(start - end);
            var x = context.X(point) + context.Offset - width / 2;
            if (length == 0 && Stacking != StackMode.None) continue;

            var bar = CreateBarGeometry(IsHorizontal
                ? new BarGeometry(pos, x, length, width)
                : new BarGeometry(x, pos, width, length));

            if (bar is { Width: > 0, Height: > 0 })
                context.Canvas.Fill(bar.X, bar.Y, bar.Width, bar.Height, bar.Radius, context.Color);

            if (length == 0)
                bar = IsHorizontal
                    ? new BarGeometry(pos - 3, x, 6, width)
                    : new BarGeometry(x, pos - 3, width, 6);

            if (Stacking == StackMode.Percent)
            {
                var text = $"{context.FormatLabel(point)}  ·  {context.SeriesName}   " + $"{context.FormatValue(point.Y!.Value)} ({segment.End - segment.Start:0.##}%)";
                context.RegisterPoint(point, bar, text);
            }
            else context.RegisterHit(point, bar);
        }
    }
}

public class BarSeries : ColumnSeries
{
    public override bool IsHorizontal => true;
}

public class LineSeries : SeriesBase
{
    private bool markers = true;
    private double stroke = 2.5;

    public bool ShowMarkers
    {
        get => markers;
        set => Set(ref markers, value);
    }

    public double StrokeWidth
    {
        get => stroke;
        set => Set(ref stroke, value > 0 && !double.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    protected virtual void DrawMarker(SeriesContext context, double x, double y)
    {
        context.Canvas.Fill(x - 4.5, y - 4.5, 9, 9, 4.5, context.Color);
        context.Canvas.Fill(x - 2, y - 2, 4, 4, 2, context.Theme.Background);
    }

    public override void Draw(SeriesContext context)
    {
        double lastX = 0, lastY = 0;
        var connected = false;
        var points = LineSampling.Reduce(Items, context);

        foreach (var point in points)
        {
            if (!point.Y.HasValue)
            {
                connected = false;
                continue;
            }

            double x = context.X(point), y = context.Y(point.Y.Value);
            if (connected) context.Canvas.Line(lastX, lastY, x, y, context.Color, StrokeWidth);
            lastX = x;
            lastY = y;
            connected = true;
            context.RegisterHit(point, new BarGeometry(x - 8, y - 8, 16, 16, 8));
        }

        if (ShowMarkers)
            foreach (var point in points)
                if (point.Y.HasValue)
                    DrawMarker(context, context.X(point), context.Y(point.Y.Value));
    }
}