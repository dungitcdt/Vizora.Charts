using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace Vizora.Charts.Wpf;

public partial class ChartControl
{
    /// <summary>Edits the current model and returns the applied XML, or null on cancellation.</summary>
    public string? ShowDesigner()
    {
        var dialog = new ChartDesignerDialog(this) { Owner = Window.GetWindow(this) };
        return dialog.ShowDialog() == true ? dialog.Design.Result : null;
    }
}

internal partial class ChartDesignerDialog : Window
{
    internal ChartDesign Design
    {
        get;
    }

    internal ChartDesignerDialog(ChartControl chart)
    {
        InitializeComponent();
        Design = new ChartDesign(chart.Model ?? throw new InvalidOperationException("No ChartModel assigned."));
        Title = Design.Text("Thiết kế biểu đồ");
        PreviewTitle.Text = Design.Text("Xem trước");
        XmlTitle.Text = Design.Text("Thiết kế XML");
        CancelDesign.Content = Design.Text("Hủy");
        Apply.Content = Design.Text("Áp dụng");
        CopyXml.Content = Design.Text("Sao chép");
        Data.Content = Design.Text("Kèm dữ liệu");
        Preview.FontFamily = chart.FontFamily;
        Preview.FontSize = chart.FontSize;
        Preview.FontWeight = chart.FontWeight;
        Preview.FontStyle = chart.FontStyle;
        BuildFields();
    }

    private ChartDesign.Page[] pages = Array.Empty<ChartDesign.Page>();
    private int active;
    private static SolidColorBrush BrushFor(int rgb)
        => new(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));

    private void BuildFields()
    {
        Preview.Model = Design.Preview;
        Data.IsChecked = Design.IncludeData;
        Count.Text = Design.Summary;
        pages = Design.Sections().ToArray();
        active = Math.Min(active, pages.Length - 1);
        Navigation.Children.Clear();
        var series = false;

        foreach (var page in pages)
        {
            if (page == pages[0] || (!series && page.Index >= 0))
            {
                series = page.Index >= 0;
                var caption = Caption(series ? Design.Text("Chuỗi dữ liệu") : Design.Text("Thiết lập"));
                caption.Margin = new Thickness(9, series ? 22 : 0, 0, 8);
                Navigation.Children.Add(caption);
            }

            var item = new Button
            {
                Tag = page,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Margin = new Thickness(0, 1, 0, 1),
                Padding = new Thickness(8, 10, 8, 10)
            };
            item.Click += (_, _) =>
            {
                if (Design.CanNavigate)
                {
                    active = Array.IndexOf(pages, page);
                    ShowPage();
                }
            };
            Navigation.Children.Add(item);
        }

        ShowPage();
    }

    private static TextBlock Caption(string text) => new()
    {
        Text = text.ToUpperInvariant(),
        FontSize = 11,
        FontWeight = FontWeights.SemiBold,
        Foreground = BrushFor(0x5c7088),
        Margin = new Thickness(0, 18, 0, 8)
    };

    private void RefreshNavigation()
    {
        Paper.Background = BrushFor(Design.Preview.Theme.Background);
        foreach (var button in Navigation.Children.OfType<Button>())
        {
            var page = (ChartDesign.Page)button.Tag;
            var selected = page == pages[active];
            button.Background = selected ? BrushFor(0xe2ecff) : Brushes.Transparent;
            button.BorderBrush = Brushes.Transparent;
            button.Foreground = BrushFor(selected ? 0x204fc0 : 0x273e57);
            var row = new DockPanel();
            var title = page.Index < 0 ? Design.Text(page.Name) : Design.SeriesName(page.Index);
            AutomationProperties.SetName(button, title);
            if (page.Index < 0)
            {
                row.Children.Add(new TextBlock
                {
                    Text = page.Icon,
                    FontFamily = new FontFamily("Segoe MDL2 Assets"),
                    FontSize = 16,
                    Width = 26,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
            else
            {
                row.Children.Add(new Border
                {
                    Width = 10,
                    Height = 10,
                    CornerRadius = new CornerRadius(3),
                    Background = BrushFor(Design.SeriesColor(page.Index)),
                    Margin = new Thickness(2, 4, 14, 0),
                    VerticalAlignment = VerticalAlignment.Top
                });
            }

            var text = new StackPanel();
            text.Children.Add(new TextBlock
            {
                Text = title,
                FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal,
                TextTrimming = TextTrimming.CharacterEllipsis,
                ToolTip = title
            });
            if (page.Index >= 0)
            {
                text.Children.Add(new TextBlock
                {
                    Text = Design.Text(page.Name),
                    FontSize = 11,
                    Foreground = BrushFor(0x586e88),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
            }

            row.Children.Add(text);
            button.Content = row;
        }
    }

    private void ShowPage()
    {
        RefreshNavigation();
        var page = pages[active];
        Heading.Text = Design.Heading(page);
        Fields.Children.Clear();
        foreach (var action in Design.GuideActions(page))
        {
            var button = new Button { Content = Design.Text(action.Text), Margin = new Thickness(0, 0, 0, 6), Padding = new Thickness(8) };
            button.Click += (_, _) =>
            {
                if (Design.CanNavigate)
                {
                    active = action.Run();
                    BuildFields();
                }
            };
            Fields.Children.Add(button);
        }
        foreach (var field in page.Fields)
        {
            if (page.Group(field.Key) is string group)
            {
                Fields.Children.Add(Caption(Design.Text(group)));
            }

            if (field.Key == "Theme" && field.Choices!.Length == 2)
            {
                var themes = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 };
                foreach (var choice in field.Choices)
                {
                    var dark = choice == "Tối";
                    var button = new Button
                    {
                        Content = Design.Text(choice),
                        Background = BrushFor(dark ? 0x172d47 : 0xf7faff),
                        Foreground = dark ? Brushes.White : BrushFor(0x213b5d),
                        BorderThickness = new Thickness(2),
                        Height = 53,
                        BorderBrush = BrushFor(field.Value == choice ? 0x3464da : 0xdbe3ef),
                        Margin = new Thickness(dark ? 4 : 0, 0, dark ? 0 : 4, 0)
                    };
                    button.Click += (_, _) =>
                    {
                        Design.Edit(field, choice);
                        RefreshNavigation();
                        foreach (var other in themes.Children.OfType<Button>())
                        {
                            other.BorderBrush = BrushFor(other == button ? 0x3464da : 0xdbe3ef);
                        }
                    };
                    themes.Children.Add(button);
                }

                Fields.Children.Add(themes);
                continue;
            }

            var editor = CreateEditor(field);
            editor.Name = field.Key;
            editor.Margin = new Thickness(0, 0, 0, 6);
            AutomationProperties.SetName(editor, Design.Text(field.Label));
            if (editor is not CheckBox)
            {
                editor.Padding = new Thickness(7, 6, 7, 6);
                Fields.Children.Add(new TextBlock
                {
                    Text = Design.Text(field.Label),
                    Margin = new Thickness(0, 3, 0, 5),
                    TextWrapping = TextWrapping.Wrap
                });
            }

            Fields.Children.Add(editor);
            if (editor is TextBox input && field.Key.EndsWith("Color", StringComparison.Ordinal))
            {
                var chips = new WrapPanel();
                foreach (var rgb in ChartPalette.All.SelectMany(p => p.Colors.Take(3)))
                {
                    var hex = DesignField.Hex(rgb);
                    var chip = new Button
                    {
                        ToolTip = hex,
                        Background = BrushFor(rgb),
                        BorderBrush = Brushes.Transparent,
                        Width = 21,
                        Height = 21,
                        Padding = new Thickness(0),
                        Margin = new Thickness(0, 0, 5, 4)
                    };
                    AutomationProperties.SetName(chip, hex);
                    chip.Click += (_, _) => input.Text = hex;
                    chips.Children.Add(chip);
                }

                Fields.Children.Add(chips);
            }
        }

        if (active == 0 && Design.Preview.Series.Count > 0)
        {
            Fields.Children.Add(Caption(Design.Text("Bảng màu chuỗi")));
            foreach (var palette in ChartPalette.All)
            {
                var band = new DockPanel();
                var chips = new StackPanel { Orientation = Orientation.Horizontal };
                DockPanel.SetDock(chips, Dock.Right);
                foreach (var rgb in palette.Colors)
                {
                    chips.Children.Add(new Border
                    {
                        Background = BrushFor(rgb),
                        Width = 15,
                        Height = 18,
                        CornerRadius = new CornerRadius(2),
                        Margin = new Thickness(2, 0, 0, 0)
                    });
                }

                band.Children.Add(chips);
                band.Children.Add(new TextBlock { Text = Design.Preview.Localization[palette.NameKey] });
                var pick = new Button
                {
                    Content = band,
                    Padding = new Thickness(10, 9, 10, 9),
                    Margin = new Thickness(0, 0, 0, 7),
                    HorizontalContentAlignment = HorizontalAlignment.Stretch
                };
                AutomationProperties.SetName(pick, Design.Preview.Localization[palette.NameKey]);
                pick.Click += (_, _) =>
                {
                    palette.ApplyTo(Design.Preview);
                    RefreshNavigation();
                };
                Fields.Children.Add(pick);
            }
        }

        Scroll.ScrollToHome();
    }

    private Control CreateEditor(DesignField field)
    {
        if (field.Choices is string[] choices)
        {
            if (choices.SequenceEqual(new[] { "true", "false" }))
            {
                var check = new CheckBox { Content = Design.Text(field.Label), IsChecked = field.Value == "true" };
                check.Click += (_, _) => Design.Edit(field, check.IsChecked == true ? "true" : "false");
                return check;
            }

            var combo = new ComboBox
            {
                ItemsSource = field.Captions!.Select(Design.Text).ToArray(),
                SelectedIndex = Array.IndexOf(choices, field.Value)
            };
            combo.SelectionChanged += (_, _) =>
            {
                if (combo.SelectedIndex >= 0)
                {
                    Design.Edit(field, choices[combo.SelectedIndex]);
                    RefreshNavigation();
                }
            };
            return combo;
        }

        var input = new TextBox { Text = field.Value };
        input.TextChanged += (_, _) =>
        {
            input.Background = Design.Edit(field, input.Text) ? Brushes.White : Brushes.MistyRose;
            Error.Text = Design.Text("Kiểm tra ô màu đỏ trước khi chuyển mục.");
            Error.Visibility = Design.CanNavigate ? Visibility.Collapsed : Visibility.Visible;
            if (field.Key == "Name" || field.Key.Contains("Color"))
            {
                RefreshNavigation();
            }
        };
        return input;
    }

    private void ToggleXml(object sender, RoutedEventArgs e) => Execute(false);

    private void CopyText(object sender, RoutedEventArgs e)
    {
        Xml.SelectAll();
        Xml.Copy();
        Xml.Focus();
    }

    private void ApplyDesign(object sender, RoutedEventArgs e) => Execute(true);

    private void Execute(bool apply)
    {
        try
        {
            var showingXml = Source.Visibility == Visibility.Visible;
            if (showingXml)
            {
                Design.Import(Xml.Text);
                if (!apply)
                {
                    BuildFields();
                }
            }
            else
            {
                Design.IncludeData = Data.IsChecked == true;
                if (!apply)
                {
                    Xml.Text = Design.Export();
                    Xml.SelectAll();
                }
            }

            if (apply)
            {
                Design.Apply();
                DialogResult = true;
                return;
            }

            Source.Visibility = showingXml ? Visibility.Collapsed : Visibility.Visible;
            Body.Visibility = showingXml ? Visibility.Visible : Visibility.Collapsed;
            Data.Visibility = Body.Visibility;
            CopyXml.Visibility = Source.Visibility;
            Toggle.Content = showingXml ? "XML..." : Design.Text("Xem trước");
            if (!showingXml)
            {
                Xml.Focus();
            }
        }
        catch (Exception e) when (ChartDesign.IsInputError(e))
        {
            MessageBox.Show(this, e.Message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
