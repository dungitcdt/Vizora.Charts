using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Vizora.Charts;

public enum LineType
{
    Straight,
    Spline,
    Step,
    StepBefore,
    StepAfter
}

public enum DashStyle
{
    Solid,
    Dash,
    Dot,
    DashDot,
    DashDotDot
}

public enum MarkerType
{
    Circle,
    Square,
    Diamond,
    Triangle,
    Cross,
    Plus
}

public class LineSeries : SeriesBase
{
    private bool markers = true;
    private double stroke = 2.5;
    private double markerSize = 9;
    private double tension = .5;
    private LineType lineType;
    private DashStyle dashStyle;
    private MarkerType markerType;

    [Category("Đường"), Description("Kiểu nối giữa các điểm dữ liệu.")]
    public LineType LineType
    {
        get => lineType;
        set => Set(ref lineType, value);
    }

    [Category("Đường"), Description("Độ căng của Spline từ 0 đến 1. Giá trị cao làm phẳng tiếp tuyến tại điểm dữ liệu.")]
    public double Tension
    {
        get => tension;
        set => Set(ref tension, value >= 0 && value <= 1 ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    [Category("Đường")]
    public DashStyle DashStyle
    {
        get => dashStyle;
        set => Set(ref dashStyle, value);
    }

    [Category("Điểm")]
    public MarkerType MarkerType
    {
        get => markerType;
        set => Set(ref markerType, value);
    }

    [Category("Điểm"), Description("Kích thước điểm tính bằng pixel độc lập với DPI.")]
    public double MarkerSize
    {
        get => markerSize;
        set => Set(ref markerSize, value > 0 && value <= 256 ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    [Category("Điểm")]
    public bool ShowMarkers
    {
        get => markers;
        set => Set(ref markers, value);
    }

    [Category("Đường")]
    public double StrokeWidth
    {
        get => stroke;
        set => Set(ref stroke, value > 0 && !double.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    public override double MarkerPadding => ShowMarkers && MarkerSize > 16 ? MarkerSize / 2 : 0;

    protected virtual void DrawMarker(SeriesContext context, double x, double y)
    {
        MarkerPainter.Draw(context.Canvas, x, y, MarkerType, MarkerSize, context.Color, context.Theme.Background);
    }

    public override void Draw(SeriesContext context)
    {
        DrawPath(context, null);
    }

    internal void DrawPath(SeriesContext context, AreaSeries? area)
    {
        var stacked = area != null && area.Stacking != StackMode.None;
        var points = area == null ? LineSampling.Reduce(Items, context) : Items;
        var run = new List<LineVertex>();
        var path = new LinePath(context, this, area);
        var index = 0;
        var radius = ShowMarkers ? Math.Max(8, MarkerSize / 2) : 8;

        foreach (var point in points)
        {
            if (point.Y is not double value)
            {
                path.Draw(run);
                run.Clear();
                continue;
            }

            var step = stacked ? context.Bars[index++] : new BarSegment(point, point.Low ?? 0, value);
            var x = context.X(point);
            var y = context.Y(step.End);
            string? label = null;
            if (area != null)
            {
                var amount = context.FormatValue(value);
                if (point.IsRange)
                {
                    amount = ChartModel.JoinValues(context.FormatValue(point.Low!.Value), " – ", amount);
                }
                label = ChartModel.JoinValues($"{context.FormatLabel(point)}  ·  {context.SeriesName}", "   ", amount);
                if (area.Stacking == StackMode.Percent && amount.Length > 0)
                {
                    label += $" ({step.End - step.Start:0.##}%)";
                }
            }
            run.Add(new LineVertex(x, y, area == null ? 0 : context.Y(step.Start), label));
        }

        path.Draw(run);
        index = 0;
        foreach (var point in points)
        {
            if (!point.Y.HasValue)
            {
                continue;
            }
            var vertex = path.Samples[index++];
            var bounds = new BarGeometry(vertex.X - radius, vertex.Y - radius, radius * 2, radius * 2, radius);
            context.RegisterPoint(point, bounds, vertex.Label);
            if (ShowMarkers)
            {
                var original = context.Color;
                context.Color = GetPointColor(point, original);
                DrawMarker(context, vertex.X, vertex.Y);
                context.Color = original;
            }
        }
    }
}
