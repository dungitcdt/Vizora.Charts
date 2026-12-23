using System;
using System.Collections.Generic;

namespace Vizora.Charts;

public enum CandleDisplayMode
{
    Candlestick,
    OHLC
}

public class CandlestickSeries : SeriesBase
{
    private CandleDisplayMode displayMode;

    public CandleDisplayMode DisplayMode
    {
        get => displayMode;
        set => Set(ref displayMode, value);
    }

    private int fallingColor = 0xe04b54;
    private double widthRatio = .84;

    public override bool UsesColumnSlot => true;

    public int RisingColor
    {
        get => Color ?? 0x009681;
        set => Color = value;
    }

    public int FallingColor
    {
        get => fallingColor;
        set => Set(ref fallingColor, value);
    }

    public double WidthRatio
    {
        get => widthRatio;
        set => Set(ref widthRatio, value > 0 && value <= 1
            ? value : throw new ArgumentOutOfRangeException(nameof(value)));
    }

    internal ChartTextKey? Validate()
    {
        var seen = new HashSet<(string?, double)>();

        foreach (var point in Items)
        {
            if (!point.Y.HasValue)
            {
                continue;
            }

            if (point.Open == null)
            {
                return ChartTextKey.CandlePrices;
            }

            if (!seen.Add((point.Category, point.X)))
            {
                return ChartTextKey.CandleTime;
            }
        }

        return null;
    }

    public override void Draw(SeriesContext context)
    {
        var width = Math.Max(1, context.SlotWidth * WidthRatio);
        var format = context.FormatValue;

        foreach (var point in Items)
        {
            if (point.Open is not double open || point.Y is not double close)
            {
                continue;
            }

            var high = point.High!.Value;
            var low = point.Low!.Value;
            var x = context.X(point) + context.Offset;

            if (x + width / 2 < context.Plot.X || x - width / 2 > context.Plot.X + context.Plot.Width)
            {
                continue;
            }

            var top = context.Y(high);
            var bottom = context.Y(low);
            var y1 = context.Y(open);
            var y2 = context.Y(close);
            var height = Math.Max(1.5, Math.Abs(y1 - y2));
            var body = new BarGeometry(x - width / 2, (y1 + y2 - height) / 2, width, height);
            var color = GetPointColor(point, close >= open ? RisingColor : FallingColor);
            if (DisplayMode == CandleDisplayMode.OHLC)
            {
                DrawOhlc(context.Canvas, point, body, top, bottom, y1, y2, color);
            }
            else
            {
                DrawCandle(context.Canvas, point, body, top, bottom, color);
            }

            var hitWidth = Math.Max(width, 5);
            var hit = new BarGeometry(x - hitWidth / 2, top - 2, hitWidth, bottom - top + 4);
            string Price(string key, double value)
            {
                var amount = format(value);
                return amount.Length == 0 ? "" : key + " " + amount;
            }
            var prices = ChartModel.JoinValues(Price(context.Localization[ChartTextKey.CandleOpen], open), "   ", Price(context.Localization[ChartTextKey.CandleHigh], high));
            prices = ChartModel.JoinValues(prices, "   ", Price(context.Localization[ChartTextKey.CandleLow], low));
            prices = ChartModel.JoinValues(prices, "   ", Price(context.Localization[ChartTextKey.CandleClose], close));
            var text = ChartModel.JoinValues($"{context.FormatLabel(point)}  ·  {context.SeriesName}", "  ", prices);
            context.RegisterPoint(point, hit, text);
        }
    }

    protected virtual void DrawOhlc(IChartCanvas canvas, ChartPoint point,
        BarGeometry body, double highY, double lowY, double openY, double closeY, int color)
    {
        var x = body.X + body.Width / 2;
        var stroke = Math.Min(2, Math.Max(1, body.Width / 5));
        canvas.Line(x, highY, x, lowY, color, stroke);
        canvas.Line(body.X, openY, x, openY, color, stroke);
        canvas.Line(x, closeY, body.X + body.Width, closeY, color, stroke);
    }

    protected virtual void DrawCandle(IChartCanvas canvas, ChartPoint point,
        BarGeometry body, double highY, double lowY, int color)
    {
        var x = body.X + body.Width / 2;
        canvas.Line(x, highY, x, lowY, color, 1);
        canvas.Fill(body.X, body.Y, body.Width, body.Height, 0, color);
    }
}
