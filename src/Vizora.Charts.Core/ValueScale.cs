using System;
using System.Linq;

namespace Vizora.Charts;

internal sealed class ValueScale
{
    public double[] Ticks
    {
        get;
    }
    public Func<double, string> Format
    {
        get;
    }
    public bool Percent
    {
        get;
    }
    public bool ClipsMinimum
    {
        get; private set;
    }
    public bool ClipsMaximum
    {
        get; private set;
    }
    public string TickText(double v) => Percent ? $"{v:0.##}%" : Format(v);
    internal bool Reversed
    {
        get; private set;
    }
    internal bool Logarithmic
    {
        get; private set;
    }
    internal bool FixedInterval
    {
        get; private set;
    }

    public double Value(double ratio)
    {
        var low = Ticks[0];
        var high = Ticks[Ticks.Length - 1];
        return Logarithmic ? Math.Exp(Math.Log(low) + ratio * (Math.Log(high) - Math.Log(low)))
            : low + ratio * (high - low);
    }

    public double Ratio(double v)
    {
        var low = Ticks[0];
        var high = Ticks[Ticks.Length - 1];
        var fraction = Logarithmic
            ? v <= 0 ? 0 : (Math.Log(v) - Math.Log(low)) / (Math.Log(high) - Math.Log(low))
            : (v - low) / (high - low);
        return Reversed ? 1 - fraction : fraction;
    }

    private ValueScale(double[] ticks, bool percent, Func<double, string> format)
    {
        Ticks = ticks;
        Percent = percent;
        Format = format;
    }

    public static ValueScale? Create(ChartModel model, BarLayout bars, ValueAxis axis, int target)
    {
        var min = double.PositiveInfinity;
        var max = double.NegativeInfinity;
        var options = model.GetAxis(axis);
        var percent = false;
        var hasNonPositive = false;
        var hasYAxis = false;
        for (var i = 0; i < model.RenderSeries.Count; i++)
        {
            var s = model.RenderSeries[i];
            if (s.Axis != axis)
            {
                continue;
            }

            hasYAxis |= !s.IsHorizontal;
            if (options.Logarithmic && s.Items.Any(p => p.Y <= 0 || p.Low <= 0))
            {
                hasNonPositive = true;
            }
            if (s.RequiresZero && !options.Logarithmic)
            {
                Include(0);
            }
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
                if (column is BarSeries { BulletTarget: double bullet, Stacking: StackMode.None })
                {
                    Include(bullet);
                }
                percent |= column.Stacking == StackMode.Percent;
                foreach (var bar in bars.Segments[i])
                {
                    Include(bar.Start);
                    Include(bar.End);
                }
            }
            else
            {
                foreach (var p in s.Items)
                {
                    if (p.Y.HasValue && (!s.UsesPointSize || p.Size > 0))
                    {
                        if (s is AreaSeries && p.IsRange)
                        {
                            Include(p.Low!.Value);
                        }
                        Include(p.Y.Value);
                    }
                }
            }
        }

        if (min > max)
        {
            min = 0;
            max = 1;
        }

        string FormatValue(double value) => model.FormatAxisValue(value, axis);
        double[]? ticks;
        if (options.Logarithmic)
        {
            if (hasNonPositive || percent || min <= 0 || max <= 0)
            {
                return null;
            }
            var low = Math.Pow(10, Math.Floor(Math.Log10(min)));
            var high = Math.Pow(10, Math.Ceiling(Math.Log10(max)));
            ticks = new[] { low, high == low ? high * 10 : high };
        }
        else if (percent)
        {
            var a = min < 0 ? -100 : 0;
            var b = max > 0 || a == 0 ? 100 : 0;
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

        var side = axis == ValueAxis.Primary ? YAxisSide.Left : YAxisSide.Right;
        var autoMin = ticks[0];
        var autoMax = ticks[ticks.Length - 1];
        var lower = options.Minimum ?? (hasYAxis ? ResolveBound(model.YAxisMinimumProvider, side, autoMin) : autoMin);
        var upper = options.Maximum ?? (hasYAxis ? ResolveBound(model.YAxisMaximumProvider, side, autoMax) : autoMax);
        if (lower >= upper || double.IsInfinity(upper - lower) || (options.Logarithmic && lower <= 0))
        {
            lower = autoMin;
            upper = autoMax;
        }
        if (double.IsInfinity(upper - lower) || (options.Logarithmic && lower <= 0))
        {
            return null;
        }

        if (options.Logarithmic)
        {
            var steps = Math.Max(1, Math.Min(Math.Max(2, target), (int)Math.Ceiling(Math.Log10(upper) - Math.Log10(lower))));
            ticks = Enumerable.Range(0, steps + 1).Select(i => i == 0 ? lower : i == steps ? upper :
                Math.Pow(10, Math.Log10(lower) + (Math.Log10(upper) - Math.Log10(lower)) * i / steps)).ToArray();
        }
        else if (options.Interval is double interval && (upper - lower) / interval <= 1000)
        {
            var count = (int)Math.Floor((upper - lower) / interval);
            ticks = Enumerable.Range(0, count + 1).Select(i => lower + i * interval)
                .Where(t => t == lower || upper - t > interval * 1e-8).Concat(new[] { upper }).ToArray();
        }
        else if (lower != autoMin || upper != autoMax)
        {
            ticks = TicksWithBounds(lower, upper, target);
        }

        return new ValueScale(ticks, percent, FormatValue)
        {
            Reversed = options.Reversed,
            Logarithmic = options.Logarithmic,
            FixedInterval = options.Interval.HasValue,
            ClipsMinimum = min < lower,
            ClipsMaximum = max > upper
        };

        void Include(double v)
        {
            if (options.Logarithmic && v <= 0)
            {
                return;
            }
            min = Math.Min(min, v);
            max = Math.Max(max, v);
        }
    }

    private static double ResolveBound(Func<YAxisSide, double, double?>? provider, YAxisSide side, double automatic)
    {
        var value = provider?.Invoke(side, automatic) ?? automatic;
        return double.IsNaN(value) || double.IsInfinity(value) ? automatic : value;
    }

    private static double[] TicksWithBounds(double minimum, double maximum, int target)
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
            if (min != 0)
            {
                min -= pad;
            }

            max += pad;
        }

        var raw = (max - min) / Math.Max(2, Math.Min(10, target));
        var unit = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        var factor = raw / unit;
        var step = unit * (factor <= 1 ? 1 : factor <= 2 ? 2 : factor <= 2.5 ? 2.5 : factor <= 5 ? 5 : 10);
        if (!(step > 0) || double.IsInfinity(step))
        {
            return null;
        }

        var first = Math.Floor(min / step);
        var count = (int)(Math.Ceiling(max / step) - first);
        if (count < 1 || count > 20)
        {
            return null;
        }

        var ticks = Enumerable.Range(0, count + 1).Select(i => (first + i) * step).ToArray();
        var span = ticks[count] - ticks[0];
        return span > 0 && !double.IsInfinity(span) ? ticks : null;
    }
}
