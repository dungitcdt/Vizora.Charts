namespace Vizora.Charts.Samples;

public sealed class DemoLegend : ChartLegend
{
    public static string[] Positions
    {
        get;
    } = new[] { "Tự động", "Trên", "Dưới", "Trái", "Phải" };
    public static string[] Fonts
    {
        get;
    } = new[] { "Theo biểu đồ", "Segoe UI", "Arial", "Georgia", "Consolas" };
    public static string[] Sizes
    {
        get;
    } = new[] { "Tự động", "11", "13", "15", "18", "22" };

    public void SelectFont(int index) => FontFamily = index == 0 ? "" : Fonts[index];
    public void SelectSize(int index) => FontSize = index == 0 ? 0 : int.Parse(Sizes[index]);

    private bool custom;
    public bool Custom
    {
        get => custom; set => Set(ref custom, value);
    }

    protected override void DrawMarker(IChartCanvas canvas, LegendItem item, BarGeometry bounds)
    {
        if (!Custom)
        {
            base.DrawMarker(canvas, item, bounds);
            return;
        }
        var x = bounds.X + bounds.Width / 2;
        var y = bounds.Y + bounds.Height / 2;
        canvas.Line(x - 7, y, x + 7, y, item.Color, 2);
        canvas.Fill(x - 4, y - 4, 8, 8, 4, item.Color);
    }
}
