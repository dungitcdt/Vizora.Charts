using System;
using System.Windows;
using System.Windows.Input;

namespace Vizora.Charts.Wpf;

public partial class ChartControl
{
    public event EventHandler? ViewChanged;
    public double ZoomFactor => renderer.ZoomFactor;

    public bool Zoom(double factor) => renderer.Zoom(factor);
    public bool ZoomAt(double factor, double x, double y) => renderer.ZoomAt(factor, x, y);
    public bool Pan(double dx, double dy) => renderer.Pan(dx, dy);
    public bool ResetView() => renderer.ResetView();
    public string TreeMapPath => renderer.TreeMapPath;
    public bool DrillUp() => renderer.DrillUp();
    public bool SelectPointAt(double x, double y) => renderer.SelectPointAt(x, y);
    public bool Execute(ChartCommand command) => renderer.Execute(command);

    private static readonly DependencyPropertyKey SelectedPointKey = DependencyProperty.RegisterReadOnly(
        nameof(SelectedPoint), typeof(PointInfo), typeof(ChartControl), new PropertyMetadata(null));

    public static readonly DependencyProperty SelectedPointProperty = SelectedPointKey.DependencyProperty;
    public PointInfo? SelectedPoint => (PointInfo?)GetValue(SelectedPointProperty);

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (renderer.IsDragging)
        {
            var p = e.GetPosition(this);
            renderer.EndDrag(p.X, p.Y);
            ReleaseMouseCapture();
            e.Handled = true;
        }

        base.OnMouseLeftButtonUp(e);
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        renderer.CancelDrag();
        base.OnLostMouseCapture(e);
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        var p = e.GetPosition(this);
        if (ZoomAt(Math.Pow(1.25, e.Delta / 120.0), p.X, p.Y))
        {
            e.Handled = true;
        }

        base.OnMouseWheel(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        var shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
        ChartCommand? command = e.Key switch
        {
            Key.Left => shift ? ChartCommand.PanLeft : ChartCommand.Previous,
            Key.Right => shift ? ChartCommand.PanRight : ChartCommand.Next,
            Key.Up => shift ? ChartCommand.PanUp : ChartCommand.Previous,
            Key.Down => shift ? ChartCommand.PanDown : ChartCommand.Next,
            Key.Add or Key.OemPlus => ChartCommand.ZoomIn,
            Key.Subtract or Key.OemMinus => ChartCommand.ZoomOut,
            Key.Home or Key.D0 or Key.NumPad0 => ChartCommand.Reset,
            Key.Enter => ChartCommand.DrillDown,
            Key.Back => ChartCommand.DrillUp,
            Key.Escape => ChartCommand.Clear,
            _ => null
        };
        if (command.HasValue && Execute(command.Value))
        {
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }
}
