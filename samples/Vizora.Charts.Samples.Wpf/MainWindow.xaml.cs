using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Vizora.Charts.Samples.Wpf;

public partial class MainWindow : Window
{
    private int revision;
    private readonly SeriesInspector inspector = new();
    public ChartModel Chart { get; } = new() { Legend = new DemoLegend() };
    [STAThread]
    public static void Main() => new Application().Run(new MainWindow());
    public MainWindow()
    {
        InitializeComponent();
        InspectorHost.Child = inspector;
        Closed += (_, _) => InspectorHost.Dispose();
        LegendSide.ItemsSource = DemoLegend.Positions;
        LegendSide.SelectedIndex = 0;
        LegendSide.SelectionChanged += (_, _) => Chart.Legend.Position = (LegendPosition)LegendSide.SelectedIndex;
        var legend = (DemoLegend)Chart.Legend;
        LegendFont.ItemsSource = DemoLegend.Fonts;
        LegendFont.SelectedIndex = 0;
        LegendFont.SelectionChanged += (_, _) =>
        {
            if (LegendFont.SelectedIndex >= 0) legend.SelectFont(LegendFont.SelectedIndex);
        };
        LegendSize.ItemsSource = DemoLegend.Sizes;
        LegendSize.SelectedIndex = 0;
        LegendSize.SelectionChanged += (_, _) =>
        {
            if (LegendSize.SelectedIndex >= 0) legend.SelectSize(LegendSize.SelectedIndex);
        };
        DataContext = this;
        var design = new MenuItem { Header = "Thiết kế..." };
        design.Click += (_, _) => OpenDesigner();
        Plot.ContextMenu = new ContextMenu();
        Plot.ContextMenu.Items.Add(design);
        Mode.ItemsSource = Gallery.Modes;
        Chart.DrillThrough += info =>
        {
            if (Mode.SelectedIndex == Gallery.DrillMode)
            {
                System.Windows.MessageBox.Show(this, Gallery.Detail(info), "Chi tiết doanh thu mẫu");
            }
        };
        Plot.SelectionChanged += (_, _) => Hint.Text = Plot.SelectedPoint?.Tooltip ?? Plot.SelectedSlice?.Tooltip ?? Gallery.GetHint(Mode.SelectedIndex);
        Plot.ViewChanged += (_, _) => RefreshZoom();
        Mode.SelectedIndex = Gallery.DefaultMode;
        Loaded += (_, _) => Plot.Focus();
    }
    private void OpenDesigner()
    {
        if (Plot.ShowDesigner() == null)
        {
            return;
        }

        inspector.Bind(Chart, true);
        var legend = Chart.Legend;
        LegendSide.SelectedIndex = (int)legend.Position;
        LegendFont.SelectedIndex = legend.FontFamily == "" ? 0 : Array.IndexOf(DemoLegend.Fonts, legend.FontFamily);
        LegendSize.SelectedIndex = legend.FontSize == 0 ? 0 : Array.IndexOf(DemoLegend.Sizes, legend.FontSize.ToString());
        if (Chart.Theme == ChartTheme.Light || Chart.Theme == ChartTheme.Dark)
        {
            Dark.IsChecked = Chart.Theme == ChartTheme.Dark;
            RefreshTheme();
        }

        if (Chart.Series.Count == 1 && Chart.Series[0] is CircularSeries pie && pie is not GaugeSeries)
        {
            Outside.IsChecked = pie.LabelPosition == PieLabelPosition.Outside;
            Lines.IsChecked = pie.ShowLeaderLines;
        }
    }

    private void ChangeMode(object sender, SelectionChangedEventArgs e)
    {
        Hint.Text = Gallery.GetHint(Mode.SelectedIndex);
        Gallery.Update(Chart, Mode.SelectedIndex, revision);
        inspector.Bind(Chart);
        RefreshLabels();
        Plot.ReplayAnimation();
        RefreshZoom();
    }
    private void Replay(object sender, RoutedEventArgs e) { Plot.ReplayAnimation(); Plot.Focus(); }
    private void RefreshZoom()
    {
        var axes = Gallery.SupportsZoom(Mode.SelectedIndex);
        ZoomLevel.Text = axes ? $"{Plot.ZoomFactor * 100:0}%" : "—";
        Minus.IsEnabled = Reset.IsEnabled = axes && Plot.ZoomFactor > 1;
        Plus.IsEnabled = axes && Plot.ZoomFactor < 32;
    }
    private void ZoomIn(object sender, RoutedEventArgs e) { Plot.Zoom(1.25); Plot.Focus(); }
    private void ZoomOut(object sender, RoutedEventArgs e) { Plot.Zoom(.8); Plot.Focus(); }
    private void ResetView(object sender, RoutedEventArgs e) { Plot.ResetView(); Plot.Focus(); }
    private void ClearSelection(object sender, RoutedEventArgs e) { Plot.ClearSelection(); Plot.Focus(); }
    private void ToggleTheme(object sender, RoutedEventArgs e) => RefreshTheme();

    private void RefreshTheme()
    {
        var dark = Dark.IsChecked == true;
        Chart.Theme = dark ? ChartTheme.Dark : ChartTheme.Light;
        Background = new SolidColorBrush(dark ? Color.FromRgb(11, 20, 35) : Color.FromRgb(241, 245, 250));
        Foreground = dark ? Brushes.WhiteSmoke : new SolidColorBrush(Color.FromRgb(23, 45, 71));
        Hint.Foreground = dark ? Brushes.LightSteelBlue : new SolidColorBrush(Color.FromRgb(83, 105, 129));
        Plot.Focus();
    }
    private void UpdateData(object sender, RoutedEventArgs e)
    {
        Gallery.UpdateData(Chart, Mode.SelectedIndex, ++revision);
        RefreshLabels();
    }

    private void ChangeLabels(object sender, RoutedEventArgs e) => RefreshLabels();

    private void RefreshLabels()
    {
        var pie = Gallery.SetPieLabels(Chart, Outside.IsChecked == true, Lines.IsChecked == true);
        PieOptions.Visibility = pie ? Visibility.Visible : Visibility.Collapsed;
    }
}
