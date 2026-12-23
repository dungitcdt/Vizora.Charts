using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Vizora.Charts.WinForms;

public partial class ChartControl
{
    private readonly Timer hoverTimer = new() { Interval = 15 };
    private Bitmap? chartLayer;
    private bool layerDirty = true;
    private bool animateHover = true;
    private int hoverDuration = 160;

    [DefaultValue(true)]
    public bool HoverAnimationEnabled
    {
        get => animateHover;
        set
        {
            if (value == animateHover)
            {
                return;
            }

            animateHover = value;
            StopHover();
            Invalidate();
        }
    }

    [DefaultValue(160)]
    public int HoverDuration
    {
        get => hoverDuration;
        set => hoverDuration = value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    }

    private void StopHover()
    {
        hoverTimer.Stop();
        renderer.ResetHover();
        if (hover != null && IsHandleCreated)
        {
            tip.Hide(this);
        }

        hover = null;
    }

    private void InvalidateChart()
    {
        StopHover();
        motion.Invalidate();
        layerDirty = true;
        Invalidate();
    }

    private void Frame(object sender, EventArgs e)
    {
        renderer.AdvanceHover(ChartRenderer.Now);
        if (!renderer.Animating)
        {
            hoverTimer.Stop();
        }

        Invalidate();
    }

    internal string? TrackPointer(double x, double y)
    {
        if (IsAnimating)
        {
            return null;
        }

        if (!animateHover)
        {
            renderer.TrackCrosshair(x, y);
            RequestFrame();
            return renderer.HitTest(x, y);
        }
        var text = renderer.HoverAt(x, y, ChartRenderer.Now, hoverDuration);
        RequestFrame();
        return text;
    }

    private void RequestFrame()
    {
        if (renderer.Animating)
        {
            if (!hoverTimer.Enabled)
            {
                hoverTimer.Start();
            }
        }
        else if (Model?.Crosshair == true || (animateHover && hoverDuration == 0))
        {
            Invalidate();
        }
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        if (!Visible)
        {
            StopHover();
            StopMotion();
        }
        else
        {
            InvalidateChart();
        }

        base.OnVisibleChanged(e);
    }

    private void PaintLayers(Graphics target)
    {
        if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
        {
            return;
        }

        var dpi = target.DpiX;
        if (chartLayer == null || chartLayer.Size != ClientSize || Math.Abs(scale * 96 - dpi) > .01)
        {
            StopHover();
            chartLayer?.Dispose();
            chartLayer = new Bitmap(ClientSize.Width, ClientSize.Height, PixelFormat.Format32bppPArgb);
            chartLayer.SetResolution(dpi, dpi);
            scale = dpi / 96f;
            motion.Invalidate();
            layerDirty = true;
        }

        if (layerDirty)
        {
            using var g = Graphics.FromImage(chartLayer);
            g.Clear(BackColor);
            g.ScaleTransform(scale, scale);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            PaintChart(new GdiCanvas(g, Font), ClientSize.Width / scale, ClientSize.Height / scale);
            layerDirty = false;
        }

        target.DrawImageUnscaled(chartLayer, 0, 0);
        if (!renderer.HasHighlight)
        {
            return;
        }

        target.ScaleTransform(scale, scale);
        target.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        renderer.DrawHover(new GdiCanvas(target, Font));
    }

    protected override void OnBackColorChanged(EventArgs e)
    {
        layerDirty = true;
        base.OnBackColorChanged(e);
    }
}
