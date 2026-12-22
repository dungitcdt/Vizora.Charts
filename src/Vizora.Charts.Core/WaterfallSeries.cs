using System;
using System.Collections.Generic;

namespace Vizora.Charts;

public class WaterfallSeries : SeriesBase
{
    private int increaseColor = 0x009681;
    private int decreaseColor = 0xdc485c;
    private double widthRatio = .82;
    private bool showConnectors = true;
    private bool showValues = true;

    public override bool UsesColumnSlot => true;
    public override bool RequiresZero => true;

    public int IncreaseColor
    {
        get => increaseColor;
        set => Set(ref increaseColor, value);
    }

    public int DecreaseColor
    {
        get => decreaseColor;
        set => Set(ref decreaseColor, value);
    }

    public double WidthRatio
    {
        get => widthRatio;
        set => Set(ref widthRatio, value > 0 && value <= 1
            ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    public bool ShowConnectors
    {
        get => showConnectors;
        set => Set(ref showConnectors, value);
    }

    public bool ShowValues
    {
        get => showValues;
        set => Set(ref showValues, value);
    }

    internal string? BuildSteps(List<BarSegment> steps)
    {
        var seen = new HashSet<string>();
        double balance = 0;
        foreach (var point in Items)
        {
            if (point.Category == null || point.Open != null || point.Row != null ||
                point.Target != null || point.GroupPath != null || !seen.Add(point.Category))
            {
                return "Waterfall cần các danh mục riêng biệt theo thứ tự phát sinh";
            }

            if (point.Y is not double value)
            {
                continue;
            }

            double start = 0;
            if (point.WaterfallKind == WaterfallPointKind.Start)
            {
                if (seen.Count != 1)
                {
                    return "Số dư đầu kỳ phải nằm ở vị trí đầu tiên";
                }
                balance = value;
            }
            else if (point.WaterfallKind == WaterfallPointKind.Change)
            {
                start = balance;
                balance += value;
                if (double.IsInfinity(balance))
                {
                    return "Tổng vượt phạm vi hiển thị";
                }
            }

            // Totals project the current balance from zero without changing it.
            steps.Add(new BarSegment(point, start, balance));
        }
        return null;
    }

    internal int StepColor(ChartPoint point, int totalColor)
    {
        if (point.WaterfallKind != WaterfallPointKind.Change || point.Y == 0)
        {
            return totalColor;
        }
        return point.Y > 0 ? IncreaseColor : DecreaseColor;
    }

    protected virtual void DrawStep(IChartCanvas canvas, BarSegment step, BarGeometry bounds, int color)
    {
        canvas.Fill(bounds.X, bounds.Y, bounds.Width, bounds.Height, bounds.Radius, color);
    }

    public override void Draw(SeriesContext context)
    {
        var canvas = context.Canvas;
        var width = context.SlotWidth * WidthRatio;
        var fontSize = (canvas as IChartTextDefaults)?.FontSize ?? 12;
        double? previousRight = null;
        double previousY = 0;

        foreach (var step in context.Bars)
        {
            var point = step.Point;
            var x = context.X(point) + context.Offset;
            var start = context.Y(step.Start);
            var end = context.Y(step.End);
            var height = Math.Max(1, Math.Abs(end - start));
            var bar = new BarGeometry(x - width / 2, (start + end - height) / 2, width, height);

            if (ShowConnectors && previousRight is double right && right < bar.X)
            {
                canvas.Line(right, previousY, bar.X, previousY, context.Theme.Muted, 1);
            }
            previousRight = bar.X + width;
            previousY = end;

            DrawStep(canvas, step, bar, GetPointColor(point, StepColor(point, context.Color)));
            var change = point.WaterfallKind == WaterfallPointKind.Change;
            var amount = change ? point.Y!.Value : step.End;
            var label = context.FormatValue(amount);
            if (change && amount > 0 && !label.StartsWith("+", StringComparison.Ordinal))
            {
                label = "+" + label;
            }

            var tooltip = $"{context.FormatLabel(point)}  ·  {context.SeriesName}   {label}";
            if (change)
            {
                var balances = ChartModel.JoinValues(context.FormatValue(step.Start), " → ", context.FormatValue(step.End));
                if (balances.Length > 0)
                {
                    tooltip += $"   ({balances})";
                }
            }
            var hit = height >= 6 ? bar : new BarGeometry(bar.X, (start + end) / 2 - 3, width, 6);
            context.RegisterPoint(point, hit, tooltip);

            if (ShowValues)
            {
                var length = canvas.Measure(label, fontSize);
                var y = end <= start ? end - fontSize * 1.6 : end + 3;
                if (y < context.Plot.Y || y + fontSize * 1.3 > context.Plot.Y + context.Plot.Height)
                {
                    y = end <= start ? start + 3 : start - fontSize * 1.6;
                }
                if (length <= context.SlotWidth)
                {
                    DrawLabel(canvas, point, label, x - length / 2, y, fontSize, context.Theme.Foreground);
                }
            }
        }
    }
}
