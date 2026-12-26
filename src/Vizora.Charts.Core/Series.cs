using System;
using System.Collections.Generic;
using System.Linq;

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
    internal ChartPoint RangePoint
    {
        get; set;
    }
    internal AreaSeries? LowerArea
    {
        get; set;
    }
    public IChartCanvas Canvas
    {
        get;
    }
    public int Color
    {
        get; internal set;
    }
    public Func<ChartPoint, double> X
    {
        get;
    }
    public Func<double, double> Y
    {
        get;
    }
    public double SlotWidth
    {
        get;
    }
    public double Offset
    {
        get;
    }
    public IReadOnlyList<BarSegment> Bars
    {
        get;
    }
    public double MaximumSize
    {
        get;
    }
    public Action<ChartPoint, BarGeometry> RegisterHit
    {
        get;
    }
    public Action<ChartPoint, BarGeometry, string?> RegisterPoint
    {
        get;
    }
    public BarGeometry Plot
    {
        get;
    }
    public ChartTheme Theme
    {
        get;
    }
    public Func<ChartPoint, string> FormatLabel
    {
        get;
    }
    public Func<double, string> FormatValue
    {
        get;
    }

    internal ChartLocalization Localization
    {
        get;
        set;
    } = null!;
    internal string NumberFormat
    {
        get;
        set;
    } = "N1";
    public string SeriesName
    {
        get;
    }

    // A region returns null outside its shape. Later registrations have priority.
    public Action<Func<double, double, string?>> RegisterRegion
    {
        get;
    }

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

public abstract partial class SeriesBase : ObservableObject
{
    private string pivotMember = "";
    private PivotAggregation aggregation;
    private bool pivotMissingAsZero;

    [System.ComponentModel.Category("Pivot")]
    [System.ComponentModel.Description("Field used to group records into series. Leave blank to disable pivoting.")]
    public string PivotMember
    {
        get => pivotMember;
        set => Set(ref pivotMember, value?.Trim() ?? "");
    }

    [System.ComponentModel.Category("Pivot")]
    [System.ComponentModel.Description("How to aggregate values in the same group at the same X position.")]
    public PivotAggregation PivotAggregation
    {
        get => aggregation;
        set => Set(ref aggregation, value);
    }

    [System.ComponentModel.Category("Pivot")]
    [System.ComponentModel.Description("Show zero for missing values.")]
    public bool PivotMissingAsZero
    {
        get => pivotMissingAsZero;
        set => Set(ref pivotMissingAsZero, value);
    }

    private string xMember = "";
    private string yMember = "";
    private Func<object, ChartPoint>? pointSelector;

    [System.ComponentModel.Category("Data source")]
    [System.ComponentModel.Description("X-axis field. Leave blank to number items starting at 1.")]
    public string XMember
    {
        get => xMember;
        set => Set(ref xMember, value?.Trim() ?? "");
    }

    [System.ComponentModel.Category("Data source")]
    [System.ComponentModel.Description("Value field. Leave blank to use Items.")]
    public string YMember
    {
        get => yMember;
        set => Set(ref yMember, value?.Trim() ?? "");
    }

    [System.ComponentModel.Browsable(false)]
    public Func<object, ChartPoint>? PointSelector
    {
        get => pointSelector;
        set => Set(ref pointSelector, value);
    }

    private string name = "";
    private int? color;
    private ValueAxis axis;

    [System.ComponentModel.Category("Series")]
    public ValueAxis Axis
    {
        get => axis;
        set => Set(ref axis, value);
    }

    private IReadOnlyList<ChartPoint> items = Array.Empty<ChartPoint>();

    [System.ComponentModel.Category("Series")]
    public string Name
    {
        get => name;
        set => Set(ref name, value);
    }

    [System.ComponentModel.Category("Series")]
    [System.ComponentModel.Description("Integer RGB color. Leave blank to use the default color.")]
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

public enum RangeLabelMode
{
    None,
    Bounds,
    Span
}

public interface IRangeSeries
{
    string LowMember
    {
        get; set;
    }
    StackMode Stacking
    {
        get;
    }
}

public class ColumnSeries : SeriesBase, IRangeSeries
{
    private string lowMember = "";

    [System.ComponentModel.Category("Data source")]
    [System.ComponentModel.Description("Lower bound field for ranges. YMember supplies the upper bound.")]
    public string LowMember
    {
        get => lowMember;
        set => Set(ref lowMember, value?.Trim() ?? "");
    }

    private RangeLabelMode rangeLabels;

    [System.ComponentModel.Category("Columns and bars")]
    [System.ComponentModel.Description("Show range endpoints or their difference when space permits.")]
    public RangeLabelMode RangeLabels
    {
        get => rangeLabels;
        set => Set(ref rangeLabels, value);
    }

    private double cornerRadius;
    private bool fillCategoryBand;

    [System.ComponentModel.Category("Columns and bars")]
    [System.ComponentModel.Description("Use the full group width for a single column slot.")]
    public bool FillCategoryBand
    {
        get => fillCategoryBand;
        set => Set(ref fillCategoryBand, value);
    }

    private double widthRatio = .88;
    private int? borderColor;
    private double borderWidth;

    [System.ComponentModel.Category("Columns and bars")]
    public double CornerRadius
    {
        get => cornerRadius;
        set => Set(ref cornerRadius, value >= 0 && !double.IsInfinity(value)
            ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    [System.ComponentModel.Category("Columns and bars")]
    public double WidthRatio
    {
        get => widthRatio;
        set => Set(ref widthRatio, value > 0 && value <= 1
            ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    [System.ComponentModel.Category("Columns and bars")]
    public int? BorderColor
    {
        get => borderColor;
        set => Set(ref borderColor, value);
    }

    [System.ComponentModel.Category("Columns and bars")]
    public double BorderWidth
    {
        get => borderWidth;
        set => Set(ref borderWidth, value >= 0 && !double.IsInfinity(value)
            ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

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

    public override bool RequiresZero => Items.Count == 0 || Items.Any(p => p.Y.HasValue && !p.IsRange);
    public override bool UsesColumnSlot => true;
    protected virtual BarGeometry CreateBarGeometry(BarGeometry bounds)
        => new BarGeometry(bounds.X, bounds.Y, bounds.Width, bounds.Height, CornerRadius);

    public override void Draw(SeriesContext context)
    {
        var width = context.SlotWidth * WidthRatio;
        foreach (var segment in context.Bars)
        {
            var point = segment.Point;
            var start = context.Y(segment.Start);
            var end = context.Y(segment.End);
            var pos = Math.Min(start, end);
            var length = Math.Abs(start - end);
            var shortRange = point.IsRange && length < 6;
            if (point.IsRange && length < 1)
            {
                pos = (start + end - 1) / 2;
                length = 1;
            }
            var x = context.X(point) + context.Offset - width / 2;
            if (length == 0 && Stacking != StackMode.None)
            {
                continue;
            }

            var bar = CreateBarGeometry(IsHorizontal
                ? new BarGeometry(pos, x, length, width)
                : new BarGeometry(x, pos, width, length));

            if (bar is { Width: > 0, Height: > 0 })
            {
                var scene = context.Canvas as ISeriesMotionCanvas;
                if (scene != null && point.IsRange)
                {
                    scene.BarOrigin = start;
                }
                var inset = Math.Min(BorderWidth, Math.Min(bar.Width, bar.Height) / 2);
                if (inset > 0)
                {
                    context.Canvas.Fill(bar.X, bar.Y, bar.Width, bar.Height, bar.Radius,
                        BorderColor ?? context.Theme.Foreground);
                }
                if (bar.Width > 2 * inset && bar.Height > 2 * inset)
                {
                    context.Canvas.Fill(bar.X + inset, bar.Y + inset, bar.Width - inset * 2,
                        bar.Height - inset * 2, Math.Max(0, bar.Radius - inset), GetPointColor(point, context.Color));
                }
                if (scene != null)
                {
                    scene.BarOrigin = null;
                }
            }

            if (point.IsRange)
            {
                var low = context.FormatValue(segment.Start);
                var high = context.FormatValue(segment.End);
                var span = context.FormatValue(segment.End - segment.Start);
                var bounds = ChartModel.JoinValues(low, " → ", high);
                var tooltip = ChartModel.JoinValues($"{context.FormatLabel(point)}  ·  {context.SeriesName}", "   ", bounds);
                if (span.Length > 0)
                {
                    tooltip += $"   (Δ {span})";
                }
                if (RangeLabels != RangeLabelMode.None)
                {
                    context.RangePoint = point;
                    DrawRangeLabels(context, bar, low, high, span);
                }
                if (shortRange)
                {
                    var middle = (start + end) / 2;
                    bar = IsHorizontal
                        ? new BarGeometry(middle - 3, x, 6, width)
                        : new BarGeometry(x, middle - 3, width, 6);
                }
                context.RegisterPoint(point, bar, tooltip);
                continue;
            }

            if (length == 0)
            {
                bar = IsHorizontal
                    ? new BarGeometry(pos - 3, x, 6, width)
                    : new BarGeometry(x, pos - 3, width, 6);
            }

            if (Stacking == StackMode.Percent)
            {
                var amount = context.FormatValue(point.Y!.Value);
                var text = $"{context.FormatLabel(point)}  ·  {context.SeriesName}";
                if (amount.Length > 0)
                {
                    text += $"   {amount} ({segment.End - segment.Start:0.##}%)";
                }
                context.RegisterPoint(point, bar, text);
            }
            else
            {
                context.RegisterHit(point, bar);
            }
        }
    }

    protected virtual void DrawRangeLabels(SeriesContext context, BarGeometry bar, string low, string high, string span)
    {
        var canvas = context.Canvas;
        var size = (canvas as IChartTextDefaults)?.FontSize ?? 12;
        var bold = (canvas as IChartTextDefaults)?.Bold ?? false;
        var color = context.Color;
        var lightness = ((color >> 16) & 255) * .299 + ((color >> 8) & 255) * .587 + (color & 255) * .114;
        var ink = lightness > 146 ? 0x142033 : 0xffffff;
        var pad = 6 + BorderWidth;
        var height = size * 1.4;
        var cx = bar.X + bar.Width / 2;
        var cy = bar.Y + bar.Height / 2;
        if (bar.Height < height + 2 * pad)
        {
            return;
        }
        if (RangeLabels == RangeLabelMode.Span)
        {
            var textWidth = canvas.Measure(span, size, bold);
            if (textWidth + 2 * pad <= bar.Width)
            {
                DrawLabel(canvas, context.RangePoint, span, cx - textWidth / 2, cy - height / 2, size, ink, bold);
            }
            return;
        }

        var a = canvas.Measure(low, size, bold);
        var b = canvas.Measure(high, size, bold);
        if (IsHorizontal)
        {
            if (bar.Width >= a + b + 2 * pad + 8)
            {
                DrawLabel(canvas, context.RangePoint, low, bar.X + pad, cy - height / 2, size, ink, bold);
                DrawLabel(canvas, context.RangePoint, high, bar.X + bar.Width - pad - b, cy - height / 2, size, ink, bold);
            }
        }
        else if (bar.Width >= Math.Max(a, b) + 2 * pad && bar.Height >= 2 * (height + pad) + 4)
        {
            DrawLabel(canvas, context.RangePoint, high, cx - b / 2, bar.Y + pad, size, ink, bold);
            DrawLabel(canvas, context.RangePoint, low, cx - a / 2, bar.Y + bar.Height - pad - height, size, ink, bold);
        }
    }
}

public class BarSeries : ColumnSeries
{
    public override bool IsHorizontal => true;

    private double? bulletTarget;

    [System.ComponentModel.Category("Bullet")]
    [System.ComponentModel.Description("Bar target value. Leave blank to hide the target.")]
    public double? BulletTarget
    {
        get => bulletTarget;
        set
        {
            if (value is double target && (double.IsNaN(target) || double.IsInfinity(target)))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            Set(ref bulletTarget, value);
        }
    }

    public override void Draw(SeriesContext context)
    {
        base.Draw(context);
        if (BulletTarget is not double target || Stacking != StackMode.None)
        {
            return;
        }

        var x = context.Y(target);
        var half = context.SlotWidth * Math.Min(.46, WidthRatio * .75);
        foreach (var segment in context.Bars)
        {
            var y = context.X(segment.Point) + context.Offset;
            context.Canvas.Line(x, y - half, x, y + half, context.Theme.Foreground, 3);
        }
    }
}
