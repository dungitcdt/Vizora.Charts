using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace Vizora.Charts.WinForms;

public partial class ChartControl
{
    private readonly ChartMotion motion = new();
    private readonly Timer motionTimer = new() { Interval = 15 };
    private bool animationEnabled = true;
    private int initialDuration = 650, updateDuration = 380;

    [DefaultValue(true)]
    public bool AnimationEnabled
    {
        get => animationEnabled;
        set
        {
            if (animationEnabled != value)
            {
                animationEnabled = value;
                InvalidateChart();
            }
        }
    }

    [DefaultValue(650)]
    public int InitialAnimationDuration
    {
        get => initialDuration;
        set
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            initialDuration = value;
            InvalidateChart();
        }
    }

    [DefaultValue(380)]
    public int UpdateAnimationDuration
    {
        get => updateDuration;
        set
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            updateDuration = value;
            InvalidateChart();
        }
    }

    [Browsable(false)]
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
        motion.Render(renderer, canvas, Model, width, height,
            AnimationEnabled && Visible && Parent != null, InitialAnimationDuration, UpdateAnimationDuration);
        if (motion.Running)
        {
            if (!motionTimer.Enabled)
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
        layerDirty = true;
        Invalidate();
    }

    private void StopMotion()
    {
        motionTimer.Stop();
        motion.Clear();
    }
}