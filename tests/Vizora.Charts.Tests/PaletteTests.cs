using System.Linq;
using Vizora.Charts.Samples;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestPalettes()
    {
        var model = new ChartModel();
        foreach (var palette in ChartPalette.All)
        {
            var colors = palette.Colors;
            Check(colors.Distinct().Count() == 6 && colors.All(c => c >= 0 && c <= 0xffffff),
                "Six distinct RGB colors for " + palette.Name);

            Gallery.Update(model, Gallery.PivotMode, 0);
            model.Theme = ChartTheme.Dark;
            palette.ApplyTo(model);
            Check(model.Theme.Background == ChartTheme.Dark.Background && model.Theme.Palette.SequenceEqual(colors),
                "Pivot keeps the dark background for " + palette.Name);

            Gallery.Update(model, 19, 0);
            var design = new ChartDesign(model);
            palette.ApplyTo(design.Preview);
            design.Apply();
            var saved = ChartXml.Deserialize(ChartXml.Serialize(model));
            Check(((PieSeries)saved.Series[0]).Colors.SequenceEqual(colors), "Palette XML " + palette.Name);

            Gallery.Update(model, Gallery.DefaultMode, 0);
            palette.ApplyTo(model);
            Check(model.Series[0].Color == colors[0] && model.Series[1].Color == colors[1],
                "Column and line palette " + palette.Name);
        }
    }
}
