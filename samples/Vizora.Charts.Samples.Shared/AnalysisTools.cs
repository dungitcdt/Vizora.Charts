using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Vizora.Charts.Samples;

public sealed class RangePanel : TableLayoutPanel
{
    private readonly TrackBar start = Slider("Từ tháng");
    private readonly TrackBar end = Slider("Đến tháng");
    private readonly Label caption = new() { AutoSize = true, Anchor = AnchorStyles.None };
    private ChartRangeSelector? selector;
    private string[] labels = Array.Empty<string>();

    private static TrackBar Slider(string label) => new()
    {
        AccessibleName = label,
        TickStyle = TickStyle.None,
        AutoSize = false,
        Dock = DockStyle.Fill,
        Height = 30,
        SmallChange = 1,
        LargeChange = 3
    };

    public RangePanel()
    {
        Name = "RangeSelector";
        AutoSize = true;
        ColumnCount = 4;
        RowCount = 1;
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var reset = new Button { Text = "Toàn bộ", AutoSize = true, FlatStyle = FlatStyle.Flat };
        Controls.Add(caption, 0, 0);
        Controls.Add(start, 1, 0);
        Controls.Add(end, 2, 0);
        Controls.Add(reset, 3, 0);
        start.ValueChanged += (_, _) => Apply(true);
        end.ValueChanged += (_, _) => Apply(false);
        reset.Click += (_, _) =>
        {
            start.Value = 0;
            end.Value = end.Maximum;
        };
    }

    public void Bind(ChartModel? model)
    {
        selector = null;
        if (model == null)
        {
            return;
        }
        var range = new ChartRangeSelector(model);
        labels = new string[range.Count];
        for (var i = 0; i < labels.Length; i++)
        {
            labels[i] = model.Series[0].Items[i].Category ?? (i + 1).ToString();
        }
        start.Maximum = end.Maximum = range.End;
        start.Value = 0;
        end.Value = range.End;
        selector = range;
        caption.Text = $"{labels[0]} – {labels[range.End]}";
    }

    private void Apply(bool fromStart)
    {
        if (selector == null)
        {
            return;
        }
        if (start.Value > end.Value)
        {
            if (fromStart)
            {
                end.Value = start.Value;
            }
            else
            {
                start.Value = end.Value;
            }
            return;
        }
        selector.Select(start.Value, end.Value);
        caption.Text = $"{labels[start.Value]} – {labels[end.Value]}";
    }
}

public static class ExportDialog
{
    public static void Save(ChartModel model, bool pdf)
    {
        using var dialog = new SaveFileDialog
        {
            Filter = pdf ? "PDF (*.pdf)|*.pdf" : "SVG (*.svg)|*.svg",
            FileName = pdf ? "Vizora.pdf" : "Vizora.svg"
        };
        if (dialog.ShowDialog() != DialogResult.OK)
        {
            return;
        }
        try
        {
            if (pdf)
            {
                File.WriteAllBytes(dialog.FileName, ChartExport.Pdf(model));
            }
            else
            {
                File.WriteAllText(dialog.FileName, ChartExport.Svg(model));
            }
        }
        catch (Exception error)
        {
            MessageBox.Show(error.Message, "Không thể xuất biểu đồ", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
