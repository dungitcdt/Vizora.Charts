using System;
using System.Windows;
using System.Windows.Threading;

namespace Vizora.Charts.Wpf;

public partial class ChartControl
{
    private readonly ChartMotion motion = new();
    private readonly DispatcherTimer motionTimer = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(16) };

    public static readonly DependencyProperty AnimationEnabledProperty = DependencyProperty.Register(
        nameof(AnimationEnabled), typeof(bool), typeof(ChartControl), new PropertyMetadata(true, AnimationChanged));

    public static readonly DependencyProperty InitialAnimationDurationProperty = DependencyProperty.Register(
        nameof(InitialAnimationDuration), typeof(int), typeof(ChartControl),
        new PropertyMetadata(650, AnimationChanged), v => (int)v >= 0);

    public static readonly DependencyProperty UpdateAnimationDurationProperty = DependencyProperty.Register(
        nameof(UpdateAnimationDuration), typeof(int), typeof(ChartControl),
        new PropertyMetadata(380, AnimationChanged), v => (int)v >= 0);

    private static void AnimationChanged(DependencyObject obj, DependencyPropertyChangedEventArgs args)
        => ((ChartControl)obj).InvalidateChart();

    public bool AnimationEnabled
    {
        get => (bool)GetValue(AnimationEnabledProperty);
        set => SetValue(AnimationEnabledProperty, value);
    }

    public int InitialAnimationDuration
    {
        get => (int)GetValue(InitialAnimationDurationProperty);
        set => SetValue(InitialAnimationDurationProperty, value);
    }

    public int UpdateAnimationDuration
    {
        get => (int)GetValue(UpdateAnimationDurationProperty);
        set => SetValue(UpdateAnimationDurationProperty, value);
    }

    private void InvalidateChart()
    {
        StopHover();
        motion.Invalidate();
        InvalidateVisual();
    }

    public bool IsAnimating => motion.Running;

    public void ReplayAnimation()
    {
        if (!AnimationEnabled || InitialAnimationDuration == 0)
        {
            return;
        }

        motion.Replay();
        InvalidateChart();
    }

    private void PaintChart(IHoverCanvas canvas, double width, double height)
    {
        // WPF can render a bound model before Loaded subscribes to its changes.
        // Avoid flashing the completed chart before the entrance starts.
        if (AnimationEnabled && InitialAnimationDuration > 0 && IsVisible && !IsLoaded)
        {
            return;
        }

        motion.Render(renderer, canvas, Model, width, height,
            AnimationEnabled && observed != null && IsVisible, InitialAnimationDuration, UpdateAnimationDuration);

        if (motion.Running)
        {
            if (!motionTimer.IsEnabled)
            {
                motionTimer.Start();
            }
        }
        else
        {
            motionTimer.Stop();
        }
    }

    private void MotionTick(object? sender, EventArgs e)
    {
        InvalidateVisual();
    }

    private void StopMotion()
    {
        motionTimer.Stop();
        motion.Clear();
    }
}