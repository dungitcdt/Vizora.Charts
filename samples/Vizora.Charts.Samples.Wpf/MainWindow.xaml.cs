using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Vizora.Charts.Samples.Wpf;

public partial class MainWindow : Window
{
    private int revision;
    private readonly RangePanel range = new();
    private readonly ChartModel detail = new();
    private ChartLink? link;
    public SampleNavigator Navigator
    {
        get;
    } = new("WPF");
    private readonly SeriesInspector inspector = new();
    public ChartModel Chart
    {
        get;
    } = new()
    {
        Legend = new DemoLegend()
    };
    [STAThread]
    public static void Main() => new Application().Run(new MainWindow());
    public MainWindow()
    {
        InitializeComponent();
        RangeHost.Child = range;
        Detail.Model = detail;
        Snapping.ItemsSource = Enum.GetValues(typeof(PixelSnappingMode));
        Snapping.SelectionChanged += (_, _) =>
        {
            if (Snapping.SelectedItem is PixelSnappingMode mode)
            {
                detail.PixelSnapping = mode;
            }
        };
        InspectorHost.Child = inspector;
        NavigatorHost.Child = Navigator;
        Closed += (_, _) =>
        {
            link?.Dispose();
            RangeHost.Dispose();
            NavigatorHost.Dispose();
            InspectorHost.Dispose();
        };
        LegendSide.ItemsSource = DemoLegend.Positions;
        LegendSide.SelectedIndex = 0;
        LegendSide.SelectionChanged += (_, _) => Chart.Legend.Position = (LegendPosition)LegendSide.SelectedIndex;
        var legend = (DemoLegend)Chart.Legend;
        LegendFont.ItemsSource = DemoLegend.Fonts;
        LegendFont.SelectedIndex = 0;
        LegendFont.SelectionChanged += (_, _) =>
        {
            if (LegendFont.SelectedIndex >= 0)
            {
                legend.SelectFont(LegendFont.SelectedIndex);
            }
        };
        LegendSize.ItemsSource = DemoLegend.Sizes;
        LegendSize.SelectedIndex = 0;
        LegendSize.SelectionChanged += (_, _) =>
        {
            if (LegendSize.SelectedIndex >= 0)
            {
                legend.SelectSize(LegendSize.SelectedIndex);
            }
        };
        DataContext = this;
        var design = new MenuItem { Header = "Thiết kế..." };
        design.Click += (_, _) => OpenDesigner();
        Plot.ContextMenu = new ContextMenu();
        Plot.ContextMenu.Items.Add(design);
        var svg = new MenuItem { Header = "Xuất SVG..." };
        var pdf = new MenuItem { Header = "Xuất PDF..." };
        svg.Click += SaveSvg;
        pdf.Click += SavePdf;
        Plot.ContextMenu.Items.Add(svg);
        Plot.ContextMenu.Items.Add(pdf);
        Navigator.SampleChanged += (_, _) => ChangeMode();
        Chart.DrillThrough += info =>
        {
            if (Navigator.SelectedIndex == Gallery.DrillMode)
            {
                System.Windows.MessageBox.Show(this, Gallery.Detail(info), "Chi tiết doanh thu mẫu");
            }
        };
        Plot.SelectionChanged += (_, _) => Hint.Text = Plot.SelectedPoint?.Tooltip ?? Plot.SelectedSlice?.Tooltip ?? Gallery.GetHint(Navigator.SelectedIndex);
        Plot.ViewChanged += (_, _) => RefreshZoom();
        Navigator.SelectedIndex = Gallery.DefaultMode;
        Loaded += (_, _) => Plot.Focus();
        ContentRendered += (_, _) => Navigator.RevealSelection();
    }
    private void DesignClicked(object sender, RoutedEventArgs e) => OpenDesigner();

    private void Shortcut(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.F &&
            System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control)
        {
            Navigator.FindSample();
            e.Handled = true;
        }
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

    private void SaveSvg(object sender, RoutedEventArgs e) => ExportDialog.Save(Chart, false);
    private void SavePdf(object sender, RoutedEventArgs e) => ExportDialog.Save(Chart, true);

    private void RefreshAnalysis()
    {
        link?.Dispose();
        link = null;
        var mode = Navigator.SelectedIndex;
        var linked = mode == Gallery.LinkedMode;
        Detail.Visibility = linked ? Visibility.Visible : Visibility.Collapsed;
        DetailColumn.Width = linked ? new GridLength(0.82, GridUnitType.Star) : new GridLength(0);
        if (linked)
        {
            link = new ChartLink(Plot, detail, (target, point) => Gallery.Detail(Chart, target, point));
        }
        RangeHost.Visibility = mode == Gallery.SelectorMode ? Visibility.Visible : Visibility.Collapsed;
        range.Bind(mode == Gallery.SelectorMode ? Chart : null);
        SvgButton.Visibility = PdfButton.Visibility = mode == Gallery.ExportMode ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ChangeMode()
    {
        Route.Text = Navigator.SectionTitle + "   /   " + Navigator.GroupTitle;
        SampleTitle.Text = Gallery.Modes[Navigator.SelectedIndex];
        if (Navigator.SelectedIndex is Gallery.DataSourceMode or Gallery.PivotMode)
        {
            Properties.IsChecked = true;
        }
        else
        {
            PreviewTab.IsChecked = true;
        }
        Hint.Text = Gallery.GetHint(Navigator.SelectedIndex);
        link?.Dispose();
        Gallery.Update(Chart, Navigator.SelectedIndex, revision);
        RefreshAnalysis();
        inspector.Bind(Chart);
        RefreshLabels();
        Plot.ReplayAnimation();
        RefreshZoom();
    }
    private void Replay(object sender, RoutedEventArgs e)
    {
        Plot.ReplayAnimation();
        Plot.Focus();
    }

    private void RefreshZoom()
    {
        var axes = Gallery.SupportsZoom(Navigator.SelectedIndex);
        ZoomLevel.Text = axes ? $"{Plot.ZoomFactor * 100:0}%" : "—";
        Minus.IsEnabled = Reset.IsEnabled = axes && Plot.ZoomFactor > 1;
        Plus.IsEnabled = axes && Plot.ZoomFactor < 32;
    }
    private void ZoomIn(object sender, RoutedEventArgs e)
    {
        Plot.Zoom(1.25);
        Plot.Focus();
    }

    private void ZoomOut(object sender, RoutedEventArgs e)
    {
        Plot.Zoom(.8);
        Plot.Focus();
    }

    private void ResetView(object sender, RoutedEventArgs e)
    {
        Plot.ResetView();
        Plot.Focus();
    }

    private void ClearSelection(object sender, RoutedEventArgs e)
    {
        Plot.ClearSelection();
        Plot.Focus();
    }

    private void ToggleTheme(object sender, RoutedEventArgs e) => RefreshTheme();

    private void RefreshTheme()
    {
        var dark = Dark.IsChecked == true;
        range.BackColor = dark ? System.Drawing.Color.FromArgb(20, 32, 51) : System.Drawing.Color.White;
        range.ForeColor = dark ? System.Drawing.Color.White : System.Drawing.Color.FromArgb(23, 45, 71);
        detail.Theme = Chart.Theme = dark ? ChartTheme.Dark : ChartTheme.Light;
        Background = new SolidColorBrush(dark ? Color.FromRgb(11, 20, 35) : Color.FromRgb(241, 245, 250));
        Foreground = dark ? Brushes.WhiteSmoke : new SolidColorBrush(Color.FromRgb(23, 45, 71));
        Resources["PanelBrush"] = dark ? new SolidColorBrush(Color.FromRgb(20, 32, 51)) : Brushes.White;
        Resources["TextBrush"] = Foreground;
        Resources["AccentBrush"] = dark ? Brushes.LightSkyBlue : new SolidColorBrush(Color.FromRgb(41, 86, 205));
        Resources["HoverBrush"] = dark ? new SolidColorBrush(Color.FromRgb(38, 55, 79)) : new SolidColorBrush(Color.FromRgb(234, 241, 255));
        Resources["SoftBrush"] = dark ? Brushes.LightSteelBlue : new SolidColorBrush(Color.FromRgb(83, 105, 132));
        inspector.SetDark(dark);
        Plot.Focus();
    }
    private void UpdateData(object sender, RoutedEventArgs e)
    {
        Gallery.UpdateData(Chart, Navigator.SelectedIndex, ++revision);
        RefreshAnalysis();
        RefreshLabels();
    }

    private void ChangeLabels(object sender, RoutedEventArgs e) => RefreshLabels();

    private void RefreshLabels()
    {
        var pie = Gallery.SetPieLabels(Chart, Outside.IsChecked == true, Lines.IsChecked == true);
        PieOptions.Visibility = pie ? Visibility.Visible : Visibility.Collapsed;
    }
}
