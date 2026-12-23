using System;
using System.ComponentModel;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Vizora.Charts.WinForms;

public partial class ChartControl : Control, IChartSelectionSource
{
    private readonly ChartRenderer renderer = new();
    private PixelSnappingMode? pendingSnapping;

    [System.ComponentModel.DefaultValue(PixelSnappingMode.Auto)]
    public PixelSnappingMode PixelSnapping
    {
        get => Model?.PixelSnapping ?? pendingSnapping ?? PixelSnappingMode.Auto;
        set
        {
            if (value is < PixelSnappingMode.None or > PixelSnappingMode.Always)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            if (Model != null)
            {
                Model.PixelSnapping = value;
            }
            else
            {
                pendingSnapping = value;
            }
        }
    }
    private readonly ToolTip tip = new();
    private ChartModel? model;
    private object? controlSource;

    [Category("Data")]
    [DefaultValue(null)]
    public object? DataSource
    {
        get => model == null ? controlSource : model.DataSource;
        set
        {
            if (model != null)
            {
                model.DataSource = value;
            }
            controlSource = value;
        }
    }

    public void RefreshData()
    {
        model?.RefreshData();
    }
    private float scale = 1;
    private string? hover;

    [Browsable(false)]
    public SliceInfo? SelectedSlice => renderer.SelectedSlice;

    public event EventHandler? SelectionChanged;
    public void ClearSelection() => renderer.ClearSelection();
    public bool SelectSliceAt(double x, double y) => renderer.SelectSliceAt(x, y);

    public ChartControl()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
        hoverTimer.Tick += Frame;
        motionTimer.Tick += MotionTick;
        renderer.ViewChanged += (_, _) =>
        {
            InvalidateChart();
            ViewChanged?.Invoke(this, EventArgs.Empty);
        };
        ResizeRedraw = true;
        BackColor = Color.White;
        renderer.SelectionChanged += (_, _) =>
        {
            InvalidateChart();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        };
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ChartModel? Model
    {
        get => model;
        set
        {
            if (model != null)
            {
                model.Changed -= RefreshChart;
            }

            model = value;
            if (model != null && pendingSnapping.HasValue)
            {
                model.PixelSnapping = pendingSnapping.Value;
                pendingSnapping = null;
            }
            if (model != null && controlSource != null)
            {
                model.DataSource = controlSource;
            }
            if (model != null && IsHandleCreated)
            {
                model.Changed += RefreshChart;
            }

            RefreshChart(this, EventArgs.Empty);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        layerDirty = true;
        if (model != null)
        {
            model.Changed -= RefreshChart;
            model.Changed += RefreshChart;
        }
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        StopMotion();
        StopHover();
        chartLayer?.Dispose();
        chartLayer = null;
        if (model != null)
        {
            model.Changed -= RefreshChart;
        }

        base.OnHandleDestroyed(e);
    }

    private void RefreshChart(object sender, EventArgs e)
    {
        renderer.InvalidateModel(model);
        InvalidateChart();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        if (IsHandleCreated)
        {
            InvalidateChart();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var state = e.Graphics.Save();
        try
        {
            PaintLayers(e.Graphics);
        }
        finally
        {
            e.Graphics.Restore(state);
        }

        base.OnPaint(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            Focus();
            if (IsAnimating)
            {
                InvalidateChart();
                base.OnMouseDown(e);
                return;
            }

            StopHover();
            Invalidate();
            if (renderer.ClickControl(e.X / scale, e.Y / scale) || (e.Clicks == 2 && renderer.ActivateAt(e.X / scale, e.Y / scale)))
            {
                base.OnMouseDown(e);
                return;
            }
            if (!SelectSliceAt(e.X / scale, e.Y / scale) && renderer.BeginDrag(e.X / scale, e.Y / scale))
            {
                Capture = true;
            }
        }

        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (renderer.IsDragging)
        {
            renderer.DragTo(e.X / scale, e.Y / scale);
            return;
        }

        var text = TrackPointer(e.X / scale, e.Y / scale);
        if (hover == text)
        {
            return;
        }

        hover = text;
        if (text == null)
        {
            tip.Hide(this);
        }
        else
        {
            tip.Show(text, this, e.X + 12, e.Y + 15);
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        renderer.LeaveHover(ChartRenderer.Now, hoverDuration);
        RequestFrame();
        tip.Hide(this);
        hover = null;
        base.OnMouseLeave(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            StopHover();
            chartLayer?.Dispose();
            chartLayer = null;
            hoverTimer.Dispose();
            StopMotion();
            motionTimer.Dispose();
            tip.Dispose();
        }

        base.Dispose(disposing);
    }
}

internal sealed class GdiCanvas : IPixelCanvas, IPolygonCanvas, IHoverCanvas, IChartFontCanvas, IChartTextDefaults, IRotatedTextCanvas
{
    private readonly Stack<GraphicsState> states = new();

    public void PushClip(double x, double y, double width, double height)
    {
        states.Push(g.Save());
        g.SetClip(new RectangleF((float)x, (float)y, (float)width, (float)height), CombineMode.Intersect);
    }

    public void PopClip() => g.Restore(states.Pop());
    private readonly Graphics g;
    public PixelSnapper Pixels
    {
        get;
    }

    public GdiCanvas(Graphics graphics, Font? font = null)
    {
        g = graphics;
        using var transform = g.Transform;
        var matrix = transform.Elements;
        Pixels = matrix[1] == 0 && matrix[2] == 0
            ? new PixelSnapper(matrix[0], matrix[3], matrix[4], matrix[5],
                g.PixelOffsetMode == PixelOffsetMode.Half ? 0 : -.5)
            : new PixelSnapper(0, 0);
        if (font == null)
        {
            return;
        }

        FontFamily = font.FontFamily.Name;
        FontSize = font.SizeInPoints * 96.0 / 72;
        Bold = font.Bold;
        Italic = font.Italic;
    }

    public double FontSize
    {
        get;
    } = 12;
    public bool Bold
    {
        get;
    }
    public double Opacity
    {
        get;
        set;
    } = 1;
    private Color Rgb(int rgb) => Color.FromArgb((int)Math.Round(Opacity * 255), Color.FromArgb(rgb));

    public string FontFamily
    {
        get;
        set;
    } = "Segoe UI";
    public bool Italic
    {
        get; set;
    }

    private Font Font(double size, bool bold) => new(FontFamily, (float)size,
        (bold ? FontStyle.Bold : FontStyle.Regular) | (Italic ? FontStyle.Italic : FontStyle.Regular), GraphicsUnit.Pixel);

    public double Measure(string text, double size, bool bold)
    {
        using var font = Font(size, bold);
        return g.MeasureString(text, font, PointF.Empty, StringFormat.GenericTypographic).Width;
    }

    public void Text(string text, double x, double y, double size, int color, bool bold)
    {
        using var font = Font(size, bold);
        using var brush = new SolidBrush(Rgb(color));
        g.DrawString(text, font, brush, (float)x, (float)y, StringFormat.GenericTypographic);
    }

    public void Line(double x1, double y1, double x2, double y2, int color, double width)
    {
        Pixels.Line(ref x1, ref y1, ref x2, ref y2, ref width);
        using var pen = new Pen(Rgb(color), (float)width);
        g.DrawLine(pen, (float)x1, (float)y1, (float)x2, (float)y2);
    }

    public void RotatedText(string text, double x, double y, double angle, double size, int color, bool bold)
    {
        var state = g.Save();

        try
        {
            g.TranslateTransform((float)x, (float)y);
            g.RotateTransform((float)angle);
            Text(text, 0, -size * .7, size, color, bold);
        }
        finally
        {
            g.Restore(state);
        }
    }

    public void FillSector(SliceGeometry g, int color)
    {
        using var path = new GraphicsPath(FillMode.Alternate);
        if (g.SweepAngle >= 360)
        {
            path.AddEllipse(Bounds(g.OuterRadius));
            if (g.InnerRadius > 0)
            {
                path.AddEllipse(Bounds(g.InnerRadius));
            }
        }
        else
        {
            path.AddArc(Bounds(g.OuterRadius), (float)g.StartAngle, (float)g.SweepAngle);
            if (g.InnerRadius > 0)
            {
                path.AddArc(Bounds(g.InnerRadius), (float)(g.StartAngle + g.SweepAngle), (float)-g.SweepAngle);
            }
            else
            {
                path.AddLine((float)g.X, (float)g.Y, (float)g.X, (float)g.Y);
            }

            path.CloseFigure();
        }

        using var brush = new SolidBrush(Rgb(color));
        this.g.FillPath(brush, path);
        return;
        RectangleF Bounds(double r) => new((float)(g.X - r), (float)(g.Y - r), (float)(2 * r), (float)(2 * r));
    }

    public void FillPolygon(IReadOnlyList<(double X, double Y)> vertices, int color, byte opacity)
    {
        if (vertices.Count < 3 || opacity == 0)
        {
            return;
        }

        var points = new PointF[vertices.Count];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = new PointF((float)vertices[i].X, (float)vertices[i].Y);
        }

        using var brush = new SolidBrush(Color.FromArgb(opacity, Rgb(color)));
        g.FillPolygon(brush, points, FillMode.Alternate);
    }

    public void Fill(double x, double y, double width, double height, double radius, int color)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        using var brush = new SolidBrush(Rgb(color));
        Pixels.Rectangle(ref x, ref y, ref width, ref height, ref radius);
        var l = (float)x;
        var t = (float)y;
        var w = (float)width;
        var h = (float)height;
        var d = (float)(radius * 2);
        // A growing bar can start below float precision at its screen coordinates.
        // GDI+ rejects AddArc when its bounding box collapses to zero.
        d = Math.Min(d, Math.Min(w, h));
        if (d < 1)
        {
            g.FillRectangle(brush, l, t, w, h);
            return;
        }

        if (d == w && d == h)
        {
            g.FillEllipse(brush, l, t, w, h);
            return;
        }

        using var path = new GraphicsPath();
        path.AddArc(l, t, d, d, 180, 90);
        path.AddArc(l + w - d, t, d, d, 270, 90);
        path.AddArc(l + w - d, t + h - d, d, d, 0, 90);
        path.AddArc(l, t + h - d, d, d, 90, 90);
        path.CloseFigure();
        g.FillPath(brush, path);
    }
}
