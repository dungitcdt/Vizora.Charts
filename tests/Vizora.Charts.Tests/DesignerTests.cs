using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Xml;
using Vizora.Charts.Samples;
using Forms = System.Windows.Forms;

namespace Vizora.Charts.Tests;

internal static partial class Program
{
    private static void TestChartXml()
    {
        for (int mode = 0; mode < Gallery.Modes.Length; mode++)
        {
            var model = new ChartModel { Legend = new DemoLegend() };
            Gallery.Update(model, mode, 0);
            var original = ChartXml.Serialize(model);
            var series = model.Series[0];
            var points = series.Items;
            var editor = new ChartDesign(model);
            editor.Preview.Title = "A & B <2026>";
            editor.Preview.Legend.Position = LegendPosition.Left;
            editor.Preview.Series[0].Color = 0x123456;
            Check(ChartXml.Serialize(model) == original, $"Detached preview {mode}");
            var style = editor.Export();
            editor.Apply();
            Check(editor.Result == style && model.Title == editor.Preview.Title &&
                model.Legend.Position == LegendPosition.Left && series.Color == 0x123456 &&
                !style.Contains("<Point ") && model.Series[0] == series && series.Items == points,
                $"Apply design without replacing data {mode}");
            Gallery.UpdateData(model, mode, 1);
            Check(model.Title == editor.Preview.Title && model.Series[0] == series &&
                series.Color == 0x123456, $"Refresh retains design {mode}");
            ChartXml.Apply(model, original);
            if (model.DataSource != null)
            {
                var detached = ChartXml.Deserialize(original);
                Check(ChartXml.Serialize(detached) == original &&
                    ChartXml.Serialize(model, false) == ChartXml.Serialize(detached, false) &&
                    model.Series[0].Items[0].Y != detached.Series[0].Items[0].Y,
                    $"Restore design while keeping live source values {mode}");
            }
            else
            {
                Check(ChartXml.Serialize(model) == original, $"Round trip including points {mode}");
            }

            if (model.Series.All(s => s.GetType().Assembly == typeof(SeriesBase).Assembly))
            {
                Check(ChartXml.Serialize(ChartXml.Deserialize(original)) == original, $"Recreate chart {mode}");
            }
        }

        var target = new ChartModel { Title = "Original" };
        target.Series.Add(new LineSeries());
        var before = ChartXml.Serialize(target);
        foreach (var invalid in new[]
        {
            before.Replace("Original", "Changed").Replace("StrokeWidth=\"", "StrokeWidth=\"-"),
            before.Replace("LineSeries", "Unknown"),
            "<!DOCTYPE Chart><Chart/>", "<Chart>"
        })
        {
            try
            {
                ChartXml.Apply(target, invalid);
                throw new Exception("Invalid XML accepted");
            }
            catch (Exception e) when (e is FormatException or XmlException)
            {
                Check(ChartXml.Serialize(target) == before, "Invalid XML leaves source intact");
            }
        }
    }

    private static void TestDesignerHosts()
    {
        Forms.Application.SetUnhandledExceptionMode(Forms.UnhandledExceptionMode.ThrowException);
        using var form = new Samples.WinForms.DemoForm { ShowInTaskbar = false, Opacity = 0 };
        form.Show();
        var chart = Descendants(form).OfType<WinForms.ChartControl>().Single(c => c.Name == "Plot");
        var item = chart.ContextMenuStrip.Items[0];
        Check(item.Text == "Thiết kế...", "WinForms context menu");
        var title = chart.Model!.Title;
        foreach (var apply in new[] { false, true })
        {
            form.BeginInvoke(new Action(() =>
            {
                var dialog = Forms.Application.OpenForms.OfType<WinForms.ChartDesignerDialog>().Single();
                dialog.Opacity = 0;

                if (!apply)
                {
                    dialog.Size = dialog.MinimumSize;
                }

                var pages = Descendants(dialog).OfType<Forms.Button>()
                    .Where(b => b.Tag is ChartDesign.Page).ToArray();
                Check(pages.Length == 9, "WinForms sections");
                pages[1].PerformClick();
                Check(Descendants(dialog).Any(c => c.Name == "FontFamily"), "WinForms legend page");
                pages[2].PerformClick();
                Check(Descendants(dialog).Any(c => c.Name == "Color"), "WinForms series page");
                pages[0].PerformClick();
                Descendants(dialog).OfType<Forms.Button>().Single(b => b.Text == "+ Reference line").PerformClick();
                Check(dialog.Design.Preview.ConstantLines.Count == 1, "WinForms add line");
                Descendants(dialog).OfType<Forms.Button>().Single(b => b.Text == "Remove guide").PerformClick();
                Check(dialog.Design.Preview.ConstantLines.Count == 0, "WinForms remove line");
                var controls = Descendants(dialog).ToList();
                controls.OfType<Forms.Button>().Single(b => b.Text == "Aurora").PerformClick();
                Check(dialog.Design.Preview.Series[0].Color == ChartPalette.Aurora.Colors[0], "WinForms Aurora palette");
                controls.OfType<Forms.Button>().Single(b => b.Text == "Ocean").PerformClick();
                Check(dialog.Design.Preview.Series[0].Color == 0x075985, "WinForms palette");
                controls.OfType<Forms.TextBox>().Single(t => t.Name == "Title").Text = "Design";
                var toggle = controls.OfType<Forms.Button>().Single(b => b.Text == "XML...");
                toggle.PerformClick();
                var xml = controls.OfType<Forms.TextBox>().Single(t => t.Name == "Xml");
                xml.Text = xml.Text.Replace("Design", "From XML");
                toggle.PerformClick();
                var button = apply ? dialog.AcceptButton : dialog.CancelButton;
                button.PerformClick();
            }));
            item.PerformClick();
            Check(chart.Model.Title == (apply ? "From XML" : title), $"WinForms designer apply={apply}");
        }

        form.Close();
        var window = new Samples.Wpf.MainWindow { ShowInTaskbar = false, Opacity = 0 };
        window.Show();
        var plot = (Wpf.ChartControl)window.FindName("Plot");
        var entry = (MenuItem)plot.ContextMenu.Items[0];
        Check((string)entry.Header == "Thiết kế...", "WPF context menu");
        title = window.Chart.Title;
        foreach (var apply in new[] { false, true })
        {
            window.Dispatcher.BeginInvoke(new Action(() =>
            {
                var dialog = window.OwnedWindows.OfType<Wpf.ChartDesignerDialog>().Single();
                dialog.Opacity = 0;

                if (!apply)
                {
                    dialog.Width = dialog.MinWidth;
                    dialog.Height = dialog.MinHeight;
                }

                var pages = dialog.Navigation.Children.OfType<Button>().ToArray();
                Check(pages.Length == 9, "WPF sections");
                pages[1].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(dialog.Fields.Children.OfType<Control>().Any(c => c.Name == "FontFamily"), "WPF legend page");
                pages[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(dialog.Fields.Children.OfType<Control>().Any(c => c.Name == "Color"), "WPF series page");
                pages[0].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                dialog.Fields.Children.OfType<Button>().Single(b => Equals(b.Content, "+ Range band"))
                    .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(dialog.Design.Preview.StripLines.Count == 1, "WPF add strip");
                dialog.Fields.Children.OfType<Button>().Single(b => Equals(b.Content, "Remove guide"))
                    .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(dialog.Design.Preview.StripLines.Count == 0, "WPF remove strip");
                var neon = dialog.Fields.Children.OfType<Button>().Single(b =>
                    System.Windows.Automation.AutomationProperties.GetName(b) == "Neon");
                neon.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(dialog.Design.Preview.Series[0].Color == ChartPalette.Neon.Colors[0], "WPF Neon palette");
                dialog.Fields.Children.OfType<Button>().Single(b =>
                    System.Windows.Automation.AutomationProperties.GetName(b) == "Classic")
                    .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(dialog.Design.Preview.Series[0].Color == 0x3464da, "WPF palette");
                dialog.Fields.Children.OfType<TextBox>().Single(t => t.Name == "Title").Text = "Design";
                dialog.Toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                dialog.Xml.Text = dialog.Xml.Text.Replace("Design", "From XML");
                dialog.Toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if (apply)
                {
                    dialog.Apply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }
                else
                {
                    dialog.Close();
                }
            }));
            entry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Check(window.Chart.Title == (apply ? "From XML" : title), $"WPF designer apply={apply}");
        }

        window.Close();
    }
}
