using System;
using System.Globalization;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Vizora.Charts.Wpf;

public partial class ChartControl : FrameworkElement, IChartSelectionSource
{
    private static DependencyProperty InheritFont(DependencyProperty property)
        => property.AddOwner(typeof(ChartControl), new FrameworkPropertyMetadata(
            property.GetMetadata(typeof(Control)).DefaultValue,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender,
            (obj, _) => ((ChartControl)obj).motion.Invalidate()));

    public static readonly DependencyProperty FontFamilyProperty = InheritFont(Control.FontFamilyProperty);
    public static readonly DependencyProperty FontSizeProperty = InheritFont(Control.FontSizeProperty);
    public static readonly DependencyProperty FontWeightProperty = InheritFont(Control.FontWeightProperty);
    public static readonly DependencyProperty FontStyleProperty = InheritFont(Control.FontStyleProperty);

    public FontFamily FontFamily
    {
        get => (FontFamily)GetValue(FontFamilyProperty);
        set => SetValue(FontFamilyProperty, value);
    }
    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }
    public FontWeight FontWeight
    {
        get => (FontWeight)GetValue(FontWeightProperty);
        set => SetValue(FontWeightProperty, value);
    }
    public FontStyle FontStyle
    {
        get => (FontStyle)GetValue(FontStyleProperty);
        set => SetValue(FontStyleProperty, value);
    }

    public static readonly DependencyProperty DataSourceProperty = DependencyProperty.Register(
        nameof(DataSource), typeof(object), typeof(ChartControl),
        new PropertyMetadata(null, (obj, e) =>
        {
            var control = (ChartControl)obj;
            if (control.Model != null)
            {
                control.Model.DataSource = e.NewValue;
            }
        }));

    public object? DataSource
    {
        get => GetValue(DataSourceProperty);
        set => SetValue(DataSourceProperty, value);
    }

    public void RefreshData()
    {
        Model?.RefreshData();
    }

    public static readonly DependencyProperty ModelProperty = DependencyProperty.Register(
        nameof(Model), typeof(ChartModel), typeof(ChartControl),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender,
            (obj, e) =>
            {
                var control = (ChartControl)obj;
                var model = (ChartModel?)e.NewValue;
                if (model != null && control.ReadLocalValue(DataSourceProperty) != DependencyProperty.UnsetValue)
                {
                    model.DataSource = control.DataSource;
                }
                if (model != null && control.pendingSnapping.HasValue)
                {
                    model.PixelSnapping = control.pendingSnapping.Value;
                    control.pendingSnapping = null;
                }
                control.Observe(model);
            }));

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
    private ChartModel? observed;

    private static readonly DependencyPropertyKey SelectedSliceKey = DependencyProperty.RegisterReadOnly(
        nameof(SelectedSlice), typeof(SliceInfo), typeof(ChartControl), new PropertyMetadata(null));

    public static readonly DependencyProperty SelectedSliceProperty = SelectedSliceKey.DependencyProperty;
    public SliceInfo? SelectedSlice => (SliceInfo?)GetValue(SelectedSliceProperty);
    public event EventHandler? SelectionChanged;
    public void ClearSelection() => renderer.ClearSelection();
    public bool SelectSliceAt(double x, double y) => renderer.SelectSliceAt(x, y);
    private readonly ToolTip tip = new() { Placement = PlacementMode.Relative, StaysOpen = true };

    public ChartModel? Model
    {
        get => (ChartModel?)GetValue(ModelProperty);
        set => SetValue(ModelProperty, value);
    }

    public ChartControl()
    {
        ClipToBounds = true;
        Focusable = true;
        hoverTimer.Tick += Frame;
        motionTimer.Tick += MotionTick;
        IsVisibleChanged += (_, _) =>
        {
            if (!IsVisible)
            {
                StopHover();
                StopMotion();
            }
            else
            {
                InvalidateChart();
            }
        };
        renderer.ViewChanged += (_, _) =>
        {
            InvalidateChart();
            ViewChanged?.Invoke(this, EventArgs.Empty);
        };
        tip.PlacementTarget = this;
        renderer.SelectionChanged += (_, _) =>
        {
            SetValue(SelectedSliceKey, renderer.SelectedSlice);
            SetValue(SelectedPointKey, renderer.SelectedPoint);
            InvalidateChart();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        };
        Loaded += (_, _) =>
        {
            Observe(Model);
            InvalidateChart();
        };
        Unloaded += (_, _) =>
        {
            StopMotion();
            Observe(null);
        };
    }

    private void Observe(ChartModel? next)
    {
        StopHover();
        motion.Invalidate();
        renderer.ResetInteraction();
        if (observed != null)
        {
            observed.Changed -= RefreshChart;
        }

        observed = IsLoaded ? next : null;
        if (observed != null)
        {
            observed.Changed += RefreshChart;
        }
    }

    private void RefreshChart(object sender, EventArgs e)
    {
        renderer.InvalidateModel(Model);
        InvalidateChart();
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        StopHover();
        dc.DrawRectangle(Brushes.White, null, new Rect(RenderSize));
        PaintChart(new WpfCanvas(dc, VisualTreeHelper.GetDpi(this).PixelsPerDip, this), ActualWidth, ActualHeight);
        dc.DrawDrawing(hoverLayer);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        var p = e.GetPosition(this);
        Focus();
        if (IsAnimating)
        {
            InvalidateChart();
            e.Handled = true;
            return;
        }

        StopHover();
        if (renderer.ClickControl(p.X, p.Y) || (e.ClickCount == 2 && renderer.ActivateAt(p.X, p.Y)))
        {
            e.Handled = true;
        }
        else if (SelectSliceAt(p.X, p.Y))
        {
            e.Handled = true;
        }
        else if (renderer.BeginDrag(p.X, p.Y))
        {
            if (CaptureMouse())
            {
                e.Handled = true;
            }
            else
            {
                renderer.CancelDrag();
            }
        }

        base.OnMouseLeftButtonDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var p = e.GetPosition(this);
        if (renderer.IsDragging)
        {
            renderer.DragTo(p.X, p.Y);
            return;
        }

        var text = TrackPointer(p.X, p.Y);
        if (text == null)
        {
            tip.IsOpen = false;
            return;
        }

        tip.Content = text;
        tip.HorizontalOffset = p.X + 12;
        tip.VerticalOffset = p.Y + 15;
        tip.IsOpen = true;
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        renderer.LeaveHover(ChartRenderer.Now, HoverDuration);
        RequestFrame();
        tip.IsOpen = false;
        base.OnMouseLeave(e);
    }
}

internal sealed class WpfCanvas : IPixelCanvas, IPolygonCanvas, IHoverCanvas, IChartFontCanvas, IChartTextDefaults, IRotatedTextCanvas
{
    public void PushClip(double x, double y, double width, double height)
        => dc.PushClip(new RectangleGeometry(new Rect(x, y, width, height)));

    public void PopClip() => dc.Pop();
    private readonly DrawingContext dc;
    private readonly double dpi;

    public PixelSnapper Pixels
    {
        get;
    }

    private static PixelSnapper DeviceGrid(ChartControl? chart, double dpi)
    {
        if (chart == null)
        {
            return new PixelSnapper(dpi, dpi);
        }
        var scale = VisualTreeHelper.GetDpi(chart);
        if (PresentationSource.FromVisual(chart)?.RootVisual is not Visual root || root == chart)
        {
            return new PixelSnapper(scale.DpiScaleX, scale.DpiScaleY);
        }
        // Account for fractional layout offsets and axis-aligned parent transforms.
        var transform = chart.TransformToAncestor(root);
        var origin = transform.Transform(new Point());
        var dx = transform.Transform(new Point(1, 0)) - origin;
        var dy = transform.Transform(new Point(0, 1)) - origin;
        if (dx.Y != 0 || dy.X != 0)
        {
            return new PixelSnapper(0, 0);
        }
        return new PixelSnapper(dx.X * scale.DpiScaleX, dy.Y * scale.DpiScaleY,
            origin.X * scale.DpiScaleX, origin.Y * scale.DpiScaleY);
    }

    public WpfCanvas(DrawingContext context, double pixelsPerDip, ChartControl? chart = null)
    {
        dc = context;
        dpi = pixelsPerDip;
        Pixels = DeviceGrid(chart, pixelsPerDip);
        if (chart == null)
        {
            return;
        }

        FontFamily = chart.FontFamily.Source;
        FontSize = chart.FontSize;
        weight = chart.FontWeight;
        Bold = weight.ToOpenTypeWeight() >= 600;
        Italic = chart.FontStyle != FontStyles.Normal;
    }

    public double Opacity
    {
        get;
        set;
    } = 1;

    private Brush Brush(int rgb, byte opacity = 255)
    {
        var brush = new SolidColorBrush(Color.FromArgb((byte)Math.Round(opacity * Opacity), (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
        brush.Freeze();
        return brush;
    }

    private readonly FontWeight weight = FontWeights.Normal;
    public double FontSize
    {
        get;
    } = 12;
    public bool Bold
    {
        get;
    }
    public string FontFamily
    {
        get;
        set;
    } = "Segoe UI";
    public bool Italic
    {
        get; set;
    }

    private FormattedText Format(string text, double size, bool bold, int color) =>
        new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily(FontFamily), Italic ? FontStyles.Italic : FontStyles.Normal,
                bold == Bold ? weight : bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal), size, Brush(color), dpi);

    public double Measure(string text, double size, bool bold) => Format(text, size, bold, 0).Width;

    public void Text(string text, double x, double y, double size, int color, bool bold)
        => dc.DrawText(Format(text, size, bold, color), new Point(x, y));

    public void Line(double x1, double y1, double x2, double y2, int color, double width)
    {
        Pixels.Line(ref x1, ref y1, ref x2, ref y2, ref width);
        dc.DrawLine(new Pen(Brush(color), width), new Point(x1, y1), new Point(x2, y2));
    }

    public void RotatedText(string text, double x, double y, double angle, double size, int color, bool bold)
    {
        dc.PushTransform(new RotateTransform(angle, x, y));

        try
        {
            Text(text, x, y - size * .7, size, color, bold);
        }
        finally
        {
            dc.Pop();
        }
    }

    public void FillSector(SliceGeometry g, int color)
    {
        var shape = new StreamGeometry { FillRule = FillRule.EvenOdd };
        using (var path = shape.Open())
        {
            // Two half arcs also cover a complete circle whose endpoints coincide.
            var start = g.StartAngle;
            var middle = start + g.SweepAngle / 2;
            var end = start + g.SweepAngle;
            var outer = g.OuterRadius;
            var inner = g.InnerRadius;
            path.BeginFigure(At(start, outer), true, true);
            path.ArcTo(At(middle, outer), new Size(outer, outer), 0, false, SweepDirection.Clockwise, true, false);
            path.ArcTo(At(end, outer), new Size(outer, outer), 0, false, SweepDirection.Clockwise, true, false);
            path.LineTo(At(end, inner), true, false);
            if (inner > 0)
            {
                path.ArcTo(At(middle, inner), new Size(inner, inner), 0, false, SweepDirection.Counterclockwise, true, false);
                path.ArcTo(At(start, inner), new Size(inner, inner), 0, false, SweepDirection.Counterclockwise, true, false);
            }
        }

        shape.Freeze();
        dc.DrawGeometry(Brush(color), null, shape);
        return;

        Point At(double angle, double radius)
        {
            var point = g.At(angle, radius);
            return new Point(point.X, point.Y);
        }
    }

    public void FillPolygon(IReadOnlyList<(double X, double Y)> vertices, int color, byte opacity)
    {
        if (vertices.Count < 3 || opacity == 0)
        {
            return;
        }

        var shape = new StreamGeometry { FillRule = FillRule.EvenOdd };
        using (var path = shape.Open())
        {
            path.BeginFigure(new Point(vertices[0].X, vertices[0].Y), true, true);
            for (var i = 1; i < vertices.Count; i++)
            {
                path.LineTo(new Point(vertices[i].X, vertices[i].Y), true, false);
            }
        }

        shape.Freeze();
        dc.DrawGeometry(Brush(color, opacity), null, shape);
    }

    public void Fill(double x, double y, double width, double height, double radius, int color)
    {
        Pixels.Rectangle(ref x, ref y, ref width, ref height, ref radius);
        dc.DrawRoundedRectangle(Brush(color), null, new Rect(x, y, width, height), radius, radius);
    }
}
