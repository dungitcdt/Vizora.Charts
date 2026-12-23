using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace Vizora.Charts.Wpf;

public partial class ChartControl
{
    private readonly DrawingGroup hoverLayer = new();
    private readonly DispatcherTimer hoverTimer = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };

    public static readonly DependencyProperty HoverAnimationEnabledProperty = DependencyProperty.Register(
        nameof(HoverAnimationEnabled), typeof(bool), typeof(ChartControl),
        new PropertyMetadata(true, (obj, _) => ((ChartControl)obj).StopHover()));

    public bool HoverAnimationEnabled
    {
        get => (bool)GetValue(HoverAnimationEnabledProperty);
        set => SetValue(HoverAnimationEnabledProperty, value);
    }

    public static readonly DependencyProperty HoverDurationProperty = DependencyProperty.Register(
        nameof(HoverDuration), typeof(int), typeof(ChartControl), new PropertyMetadata(160), value => (int)value >= 0);

    public int HoverDuration
    {
        get => (int)GetValue(HoverDurationProperty);
        set => SetValue(HoverDurationProperty, value);
    }

    private void StopHover()
    {
        hoverTimer.Stop();
        renderer.ResetHover();
        if (hoverLayer.Children.Count > 0)
        {
            hoverLayer.Children.Clear();
        }

        tip.IsOpen = false;
    }

    private void Frame(object? sender, EventArgs e)
    {
        renderer.AdvanceHover(ChartRenderer.Now);
        if (!renderer.Animating)
        {
            hoverTimer.Stop();
        }

        using var overlay = hoverLayer.Open();
        renderer.DrawHover(new WpfCanvas(overlay, VisualTreeHelper.GetDpi(this).PixelsPerDip, this));
    }

    internal string? TrackPointer(double x, double y)
    {
        if (IsAnimating)
        {
            return null;
        }

        if (!HoverAnimationEnabled)
        {
            renderer.TrackCrosshair(x, y);
            RequestFrame();
            return renderer.HitTest(x, y);
        }
        var text = renderer.HoverAt(x, y, ChartRenderer.Now, HoverDuration);
        RequestFrame();
        return text;
    }

    private void RequestFrame()
    {
        if (renderer.Animating)
        {
            if (!hoverTimer.IsEnabled)
            {
                hoverTimer.Start();
            }
        }
        else if (Model?.Crosshair == true || HoverDuration == 0)
        {
            Frame(this, EventArgs.Empty);
        }
    }
}
