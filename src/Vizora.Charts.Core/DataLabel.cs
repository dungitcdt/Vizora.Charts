using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Vizora.Charts;

public enum LabelPosition
{
    Auto, Center, InsideStart, InsideEnd, OutsideEnd, Top, Bottom, Left, Right
}

[TypeConverter(typeof(ExpandableObjectConverter))]
public sealed class DataLabel : ObservableObject
{
    private bool visible;
    public bool Visible
    {
        get => visible;
        set => Set(ref visible, value);
    }

    private LabelPosition position;
    public LabelPosition Position
    {
        get => position;
        set => Set(ref position, value);
    }

    private string format = "";
    public string Format
    {
        get => format;
        set => Set(ref format, (value != null) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private double angle;
    public double Angle
    {
        get => angle;
        set => Set(ref angle, (value >= -360 && value <= 360) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private double padding = 3;
    public double Padding
    {
        get => padding;
        set => Set(ref padding, (value >= 0 && value <= 100) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private double cornerRadius = 3;
    public double CornerRadius
    {
        get => cornerRadius;
        set => Set(ref cornerRadius, (value >= 0 && value <= 100) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private bool allowOverlap;
    public bool AllowOverlap
    {
        get => allowOverlap;
        set => Set(ref allowOverlap, value);
    }

    private int? textColor;
    public int? TextColor
    {
        get => textColor;
        set => Set(ref textColor, value);
    }

    private int? backgroundColor;
    public int? BackgroundColor
    {
        get => backgroundColor;
        set => Set(ref backgroundColor, value);
    }
}

public abstract partial class SeriesBase
{
    private DataLabel? dataLabel;
    private Func<ChartPoint, int?>? pointColorProvider;

    [Browsable(false)]
    public Func<ChartPoint, int?>? PointColorProvider
    {
        get => pointColorProvider;
        set => Set(ref pointColorProvider, value);
    }

    private double colorThreshold;
    public double ColorThreshold
    {
        get => colorThreshold;
        set => Set(ref colorThreshold, (!double.IsInfinity(value) && !double.IsNaN(value)) ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    private int? belowThresholdColor;
    public int? BelowThresholdColor
    {
        get => belowThresholdColor;
        set => Set(ref belowThresholdColor, value);
    }

    private int? aboveThresholdColor;
    public int? AboveThresholdColor
    {
        get => aboveThresholdColor;
        set => Set(ref aboveThresholdColor, value);
    }

    public virtual int GetPointColor(ChartPoint point, int fallback)
    {
        if (PointColorProvider?.Invoke(point) is int custom)
        {
            return custom;
        }
        if (point.Y is double value)
        {
            return (value < ColorThreshold ? BelowThresholdColor : AboveThresholdColor) ?? fallback;
        }
        return fallback;
    }

    public DataLabel DataLabel
    {
        get
        {
            if (dataLabel == null)
            {
                dataLabel = new DataLabel();
                ObserveLabel();
            }
            return dataLabel;
        }
    }

    private void ObserveLabel()
    {
        dataLabel!.PropertyChanged += (_, _) => RaiseChanged(nameof(DataLabel));
    }

    internal override ObservableObject CopyForDesign()
    {
        var copy = (SeriesBase)base.CopyForDesign();
        if (dataLabel != null)
        {
            copy.dataLabel = (DataLabel)dataLabel.CopyForDesign();
            copy.ObserveLabel();
        }
        return copy;
    }
}

public sealed partial class ChartRenderer
{
    private void DrawDataLabels(IChartCanvas canvas, ChartModel model, double size, bool bold)
    {
        var occupied = new List<BarGeometry>();
        foreach (var hit in hits)
        {
            var series = hit.Series;
            if (series is not (ColumnSeries or LineSeries or ScatterSeries) ||
                !series.DataLabel.Visible || hit.Point is not ChartPoint point || point.Y is not double value ||
                point.IsRange || !plot.Contains(hit.X, hit.Y) && series is not ColumnSeries)
            {
                continue;
            }

            var options = series.DataLabel;
            var text = model.FormatValue(value, series.Axis);
            if (options.Format.Length > 0)
            {
                var unit = model.GetAxis(series.Axis).NumericScaleUnit ?? model.NumericScaleUnit;
                try
                {
                    text = (value / unit.GetDivisor()).ToString(options.Format);
                }
                catch (FormatException)
                {
                    // Keep the normal value formatter while editing an incomplete format.
                }
            }
            if (string.IsNullOrEmpty(text))
            {
                continue;
            }

            var width = canvas.Measure(text, size, bold);
            var angle = canvas is IRotatedTextCanvas ? options.Angle : 0;
            var radians = angle * Math.PI / 180;
            var cos = Math.Cos(radians);
            var sin = Math.Sin(radians);
            var w = Math.Abs(width * cos) + Math.Abs(size * 1.4 * sin) + 2 * options.Padding;
            var h = Math.Abs(width * sin) + Math.Abs(size * 1.4 * cos) + 2 * options.Padding;
            var box = hit.Bounds;
            var position = options.Position;
            var horizontal = series.IsHorizontal;
            var positive = value >= 0;
            if (position == LabelPosition.Auto)
            {
                position = series is ColumnSeries { Stacking: not StackMode.None }
                    ? LabelPosition.Center : LabelPosition.OutsideEnd;
            }
            double cx = hit.X, cy = hit.Y;
            if (position is LabelPosition.InsideEnd or LabelPosition.InsideStart or LabelPosition.OutsideEnd)
            {
                var end = position == LabelPosition.InsideStart ? !positive : positive;
                var outside = position == LabelPosition.OutsideEnd;
                if (horizontal)
                {
                    cx += (end ? 1 : -1) * (box.Width / 2 + (outside ? 1 : -1) * (w / 2 + 1));
                }
                else
                {
                    cy += (end ? -1 : 1) * (box.Height / 2 + (outside ? 1 : -1) * (h / 2 + 1));
                }
            }
            else if (position is LabelPosition.Top or LabelPosition.Bottom)
            {
                cy += (position == LabelPosition.Top ? -1 : 1) * ((box.Height + h) / 2 + 1);
            }
            else if (position is LabelPosition.Left or LabelPosition.Right)
            {
                cx += (position == LabelPosition.Left ? -1 : 1) * ((box.Width + w) / 2 + 1);
            }

            if (w > plot.Width || h > plot.Height || box.X + box.Width < plot.X ||
                box.X > plot.X + plot.Width || box.Y > plot.Y + plot.Height || box.Y + box.Height < plot.Y)
            {
                continue;
            }
            var x = Math.Max(plot.X, Math.Min(plot.X + plot.Width - w, cx - w / 2));
            var y = Math.Max(plot.Y, Math.Min(plot.Y + plot.Height - h, cy - h / 2));
            if (!options.AllowOverlap && occupied.Exists(b =>
                b.X < x + w && b.X + b.Width > x && b.Y < y + h && b.Y + b.Height > y))
            {
                continue;
            }
            occupied.Add(new BarGeometry(x, y, w, h));
            series.DrawLabel(canvas, point, text, x + w / 2 - width * cos / 2,
                y + h / 2 - (angle == 0 ? size * .7 : width * sin / 2), size,
                options.TextColor ?? Ink, bold, options.BackgroundColor, angle);
        }
    }
}
