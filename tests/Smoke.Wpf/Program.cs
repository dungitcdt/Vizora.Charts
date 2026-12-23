using System;
using Vizora.Charts;
using Vizora.Charts.Wpf;

internal static class Program
{
    [STAThread]
    static int Main()
    {
        var model = new ChartModel { Theme = ChartTheme.Dark };
        model.Series.Add(new LineSeries { Items = new[] { new ChartPoint("A", 2), new ChartPoint("B", 4) } });
        var chart = new ChartControl { Model = model };
        var size = new System.Windows.Size(600, 320);
        chart.Measure(size);
        chart.Arrange(new System.Windows.Rect(size));
        chart.UpdateLayout();
        var image = new System.Windows.Media.Imaging.RenderTargetBitmap(600, 320, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        image.Render(chart);
        if (!chart.Execute(ChartCommand.Next) || chart.SelectedPoint?.Point.Y != 2 || !chart.Zoom(2))
        {
            return 1;
        }

        Console.WriteLine("PASS Wpf package and transitive Core");
        return 0;
    }
}
