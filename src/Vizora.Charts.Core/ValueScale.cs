using System;
using System.Linq;

namespace Vizora.Charts;

internal sealed class ValueScale
{
    public double[] Ticks { get; }
    public Func<double, string> Format { get; }
    public bool Percent { get; }
    public bool ClipsMaximum { get; private set; }
    public string TickText(double v) => Percent ? $"{v:0.##}%" : Format(v);
    public double Value(double ratio) => Ticks[0] + ratio * (Ticks[Ticks.Length - 1] - Ticks[0]);
    public double Ratio(double v) => (v - Ticks[0]) / (Ticks[Ticks.Length - 1] - Ticks[0]);

    private ValueScale(double[] ticks, bool percent, Func<double, string> format)
    {
        Ticks = ticks;
        Percent = percent;
        Format = format;
    }

    public static ValueScale? Create(ChartModel model, BarLayout bars, ValueAxis axis, int target)
    {
        double min = double.PositiveInfinity, max = double.NegativeInfinity;
        var percent = false;
        var hasYAxis = false;
        for (var i = 0; i < model.RenderSeries.Count; i++)
        {
            var s = model.RenderSeries[i];
            if (s.Axis != axis) continue;
            hasYAxis |= !s.IsHorizontal;
            if (s.RequiresZero) Include(0);
            if (s is CandlestickSeries)
            {
                foreach (var point in s.Items)
                {
                    if (point.High.HasValue && point.Low.HasValue)
                    {
                        Include(point.High.Value);
                        Include(point.Low.Value);
                    }
                }
            }
            else if (s is WaterfallSeries or AreaSeries { Stacking: not StackMode.None })
            {
                percent |= s is AreaSeries { Stacking: StackMode.Percent };
                foreach (var step in bars.Segments[i])
                {
                    Include(step.Start);
                    Include(step.End);
                }
            }
            else if (s is ColumnSeries column)
            {
                percent |= column.Stacking == StackMode.Percent;
                foreach (var bar in bars.Segments[i])
                {
                    Include(bar.Start);
                    Include(bar.End);
                }
            }
            else
                foreach (var p in s.Items)
                    if (p.Y.HasValue && (!s.UsesPointSize || p.Size > 0))
                        Include(p.Y.Value);
        }

        if (min > max)
        {
            min = 0;
            max = 1;
        }

        string FormatValue(double value) => model.FormatValue(value, axis);
        double[]? ticks;
        if (percent)
        {
            int a = min < 0 ? -100 : 0, b = max > 0 || a == 0 ? 100 : 0;
            var delta = target < 4 ? 100 : b - a == 200 ? 50 : 25;
            ticks = Enumerable.Range(0, (b - a) / delta + 1).Select(i => (double)(a + i * delta)).ToArray();
        }
        else
        {
            ticks = NiceTicks(min, max, target);
        }

        if (ticks == null)
        {
            return null;
        }

        var clipsMaximum = false;
        if (hasYAxis && model.YAxisMaximumProvider is { } provider)
        {
            var side = axis == ValueAxis.Primary ? YAxisSide.Left : YAxisSide.Right;
            var automatic = ticks[ticks.Length - 1];
            if (provider(side, automatic) is double limit && limit != automatic &&
                limit > ticks[0] && !double.IsInfinity(limit - ticks[0]))
            {
                ticks = TicksWithMaximum(ticks[0], limit, target);
                clipsMaximum = max > limit;
            }
        }

        return new ValueScale(ticks, percent, FormatValue) { ClipsMaximum = clipsMaximum };

        void Include(double v)
        {
            min = Math.Min(min, v);
            max = Math.Max(max, v);
        }
    }

    private static double[] TicksWithMaximum(double minimum, double maximum, int target)
    {
        // Keep both bounds exact. Skip nearby interior ticks so their labels don't overlap.
        var ticks = NiceTicks(minimum, maximum, target);
        if (ticks == null)
        {
            return new[] { minimum, maximum };
        }

        var spacing = (ticks[1] - ticks[0]) * .55;
        return new[] { minimum }
            .Concat(ticks.Where(t => t - minimum >= spacing && maximum - t >= spacing))
            .Concat(new[] { maximum })
            .ToArray();
    }

    public static double[]? NiceTicks(double min, double max, int target)
    {
        if (min == max)
        {
            var pad = Math.Max(1, Math.Abs(min) * .1);
            if (min != 0) min -= pad;
            max += pad;
        }

        var raw = (max - min) / Math.Max(2, Math.Min(10, target));
        var unit = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        var factor = raw / unit;
        var step = unit * (factor <= 1 ? 1 : factor <= 2 ? 2 : factor <= 2.5 ? 2.5 : factor <= 5 ? 5 : 10);
        if (!(step > 0) || double.IsInfinity(step)) return null;
        var first = Math.Floor(min / step);
        var count = (int)(Math.Ceiling(max / step) - first);
        if (count < 1 || count > 20) return null;
        var ticks = Enumerable.Range(0, count + 1).Select(i => (first + i) * step).ToArray();
        var span = ticks[count] - ticks[0];
        return span > 0 && !double.IsInfinity(span) ? ticks : null;
    }
}
