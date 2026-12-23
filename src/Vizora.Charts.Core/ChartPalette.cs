using System;
using System.Collections.Generic;
using System.Linq;

namespace Vizora.Charts;

public sealed class ChartPalette
{
    public static ChartPalette Classic
    {
        get;
    } = new(ChartTextKey.Classic,
        0x3464da, 0x009681, 0xe57936, 0x834ec1, 0xc6476a, 0x4284ad);

    public static ChartPalette Ocean
    {
        get;
    } = new(ChartTextKey.Ocean,
        0x075985, 0x0d9488, 0x38bdf8, 0x4338ca, 0x2dd4bf, 0x0284c7);

    public static ChartPalette Sunset
    {
        get;
    } = new(ChartTextKey.Sunset,
        0xe05b40, 0x8b5cf6, 0xf59e0b, 0xdb2777, 0xf97316, 0x6b4195);

    public static ChartPalette Aurora
    {
        get;
    } = new(ChartTextKey.Aurora,
        0x635bdf, 0x0aa699, 0xf06a72, 0x3698e4, 0xe6a12b, 0xa955bc);

    public static ChartPalette Lagoon
    {
        get;
    } = new(ChartTextKey.Lagoon,
        0x007f89, 0xf18c45, 0x3167b5, 0x47b995, 0xc75178, 0x8b6ccd);

    public static ChartPalette Terra
    {
        get;
    } = new(ChartTextKey.Terra,
        0xbb5640, 0x477d65, 0xd59a38, 0x76526a, 0x759bb0, 0xa0a650);

    public static ChartPalette Sorbet
    {
        get;
    } = new(ChartTextKey.Sorbet,
        0xdd638f, 0x5598cf, 0xf2a65a, 0x9374d4, 0x4cb8a1, 0xe3785a);

    public static ChartPalette Nordic
    {
        get;
    } = new(ChartTextKey.Nordic,
        0x395c82, 0xc78151, 0x518e9a, 0x916680, 0x82975c, 0x7184c0);

    public static ChartPalette Neon
    {
        get;
    } = new(ChartTextKey.Neon,
        0x28d8dd, 0xfd679c, 0xa1dd51, 0x9f87ff, 0xffc558, 0x459cff);

    public static IReadOnlyList<ChartPalette> All
    {
        get;
    } = Array.AsReadOnly(new[]
    {
        Classic, Ocean, Sunset, Aurora, Lagoon, Terra, Sorbet, Nordic, Neon
    });

    internal ChartTextKey NameKey
    {
        get;
    }
    public string Name
    {
        get;
    }
    public IReadOnlyList<int> Colors
    {
        get;
    }

    private ChartPalette(ChartTextKey nameKey, params int[] colors)
    {
        NameKey = nameKey;
        Name = nameKey.ToString();
        Colors = Array.AsReadOnly(colors);
    }

    public void ApplyTo(ChartModel model)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }

        model.BeginUpdate();
        try
        {
            for (var i = 0; i < model.Series.Count; i++)
            {
                var series = model.Series[i];
                if (series.PivotMember.Length > 0)
                {
                    var theme = model.Theme;
                    model.Theme = new ChartTheme(theme.Background, theme.Foreground, theme.Muted,
                        theme.Grid, theme.Baseline, theme.Highlight, Colors.ToArray());
                    series.Color = null;
                    continue;
                }
                if (series is HeatMapSeries heat)
                {
                    heat.LowColor = HeatMapSeries.Blend(0xffffff, Colors[0], .12);
                    heat.MiddleColor = Colors[1];
                    heat.HighColor = HeatMapSeries.Blend(Colors[0], 0x000000, .3);
                }
                else if (series is TreeMapSeries tree)
                {
                    tree.Color = null;
                    tree.Colors = Colors;
                }
                else if (series is FunnelSeries funnel)
                {
                    funnel.Color = null;
                    funnel.Colors = Colors;
                }
                else if (series is SankeySeries flow)
                {
                    flow.Color = null;
                    flow.Colors = Colors;
                }
                else if (series is CircularSeries pie)
                {
                    pie.Colors = Colors;
                }
                else
                {
                    series.Color = Colors[i % Colors.Count];
                    if (series is CandlestickSeries candle)
                    {
                        candle.FallingColor = Colors[(i + 1) % Colors.Count];
                    }
                    else if (series is WaterfallSeries waterfall)
                    {
                        waterfall.IncreaseColor = Colors[(i + 1) % Colors.Count];
                        waterfall.DecreaseColor = Colors[(i + 2) % Colors.Count];
                    }
                }
            }
        }
        finally
        {
            model.EndUpdate();
        }
    }
}
