using System;
using System.Windows.Forms;

namespace Vizora.Charts.WinForms;

public partial class ChartControl
{
    public event EventHandler? ViewChanged;
    public double ZoomFactor => renderer.ZoomFactor;
    public bool Zoom(double factor) => renderer.Zoom(factor);
    public bool ZoomAt(double factor, double x, double y) => renderer.ZoomAt(factor, x, y);
    public bool Pan(double dx, double dy) => renderer.Pan(dx, dy);
    public bool ResetView() => renderer.ResetView();
    [System.ComponentModel.Browsable(false)]
    public string TreeMapPath => renderer.TreeMapPath;
    public bool DrillUp() => renderer.DrillUp();
    public bool SelectPointAt(double x, double y) => renderer.SelectPointAt(x, y);
    public bool Execute(ChartCommand command) => renderer.Execute(command);

    [System.ComponentModel.Browsable(false)]
    public PointInfo? SelectedPoint => renderer.SelectedPoint;

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && renderer.IsDragging)
        {
            renderer.EndDrag(e.X / scale, e.Y / scale);
            Capture = false;
        }

        base.OnMouseUp(e);
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        if (!Capture)
        {
            renderer.CancelDrag();
        }

        base.OnMouseCaptureChanged(e);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        if (ZoomAt(Math.Pow(1.25, e.Delta / 120.0), e.X / scale, e.Y / scale) && e is HandledMouseEventArgs handled)
        {
            handled.Handled = true;
        }

        base.OnMouseWheel(e);
    }

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is
        Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.Escape
        || ((keyData & Keys.KeyCode) is Keys.Enter or Keys.Back && Model?.Series.Count == 1 &&
            Model.Series[0] is TreeMapSeries { DrillDownEnabled: true })
        || ((keyData & Keys.KeyCode) is Keys.Enter or Keys.Back && Model?.DrillDownProvider != null)
        || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        var shift = e.Shift;
        ChartCommand? command = e.KeyCode switch
        {
            Keys.Left => shift ? ChartCommand.PanLeft : ChartCommand.Previous,
            Keys.Right => shift ? ChartCommand.PanRight : ChartCommand.Next,
            Keys.Up => shift ? ChartCommand.PanUp : ChartCommand.Previous,
            Keys.Down => shift ? ChartCommand.PanDown : ChartCommand.Next,
            Keys.Add or Keys.Oemplus => ChartCommand.ZoomIn,
            Keys.Subtract or Keys.OemMinus => ChartCommand.ZoomOut,
            Keys.Home or Keys.D0 or Keys.NumPad0 => ChartCommand.Reset,
            Keys.Enter => ChartCommand.DrillDown,
            Keys.Back => ChartCommand.DrillUp,
            Keys.Escape => ChartCommand.Clear,
            _ => null
        };
        if (command.HasValue && Execute(command.Value))
        {
            e.SuppressKeyPress = true;
        }

        base.OnKeyDown(e);
    }
}
