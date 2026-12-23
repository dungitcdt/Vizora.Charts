using System;
using Vizora.Charts;
using Vizora.Charts.WinForms;

internal static class Program
{
    [STAThread]
    static int Main()
    {
        var model = new ChartModel { Theme = ChartTheme.Dark };
        model.Series.Add(new LineSeries { Items = new[] { new ChartPoint("A", 2), new ChartPoint("B", 4) } });
        using var chart = new ChartControl { Model = model, Width = 600, Height = 320 };
        using var image = new System.Drawing.Bitmap(600, 320);
        chart.DrawToBitmap(image, chart.ClientRectangle);
        if (!chart.Execute(ChartCommand.Next) || chart.SelectedPoint?.Point.Y != 2 || !chart.Zoom(2))
        {
            return 1;
        }

        Console.WriteLine("PASS WinForms package and transitive Core");
        return 0;
    }
}
