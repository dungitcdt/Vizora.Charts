using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Vizora.Charts;

// Both formats use the same paths. Text outlines keep labels portable across machines.
public static class ChartExport
{
    public static string Svg(ChartModel model, int width = 1200, int height = 720)
    {
        using var canvas = Render(model, width, height, false);
        return $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" " +
            $"viewBox=\"0 0 {width} {height}\">\n{canvas.Content}</svg>";
    }

    public static byte[] Pdf(ChartModel model, int width = 1200, int height = 720)
    {
        using var canvas = Render(model, width, height, true);
        return canvas.Document(width, height);
    }

    private static VectorCanvas Render(ChartModel model, int width, int height, bool pdf)
    {
        if (model == null)
        {
            throw new ArgumentNullException(nameof(model));
        }
        if (width <= 0 || height <= 0 || width > 19200 || height > 19200)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Each dimension must be between 1 and 19200 DIP.");
        }
        var canvas = new VectorCanvas(pdf);
        try
        {
            canvas.Fill(0, 0, width, height, 0, model.Theme.Background);
            new ChartRenderer().Draw(canvas, model, width, height);
            return canvas;
        }
        catch
        {
            canvas.Dispose();
            throw;
        }
    }

    private sealed class VectorCanvas : IChartFontCanvas, IPolygonCanvas, IClipCanvas, ICircularCanvas,
        IRotatedTextCanvas, IChartTextDefaults, IDisposable
    {
        private readonly bool pdf;
        private readonly Bitmap pixel = new(1, 1);
        private readonly Graphics graphics;
        private readonly HashSet<byte> alphas = new();
        private int clip;
        internal readonly StringBuilder Content = new();
        public string FontFamily
        {
            get;
            set;
        } = "Segoe UI";
        public bool Italic
        {
            get; set;
        }
        public double FontSize => 12;
        public bool Bold => false;

        internal VectorCanvas(bool pdf)
        {
            this.pdf = pdf;
            graphics = Graphics.FromImage(pixel);
            graphics.PageUnit = GraphicsUnit.Pixel;
        }

        public void Dispose()
        {
            graphics.Dispose();
            pixel.Dispose();
        }

        private static string N(double value) => value.ToString("0.####", CultureInfo.InvariantCulture);
        private static string RGB(int c) =>
            $"{N((c >> 16 & 255) / 255d)} {N((c >> 8 & 255) / 255d)} {N((c & 255) / 255d)}";

        private Font Font(double size, bool bold) => new(FontFamily, (float)size,
            (bold ? FontStyle.Bold : FontStyle.Regular) | (Italic ? FontStyle.Italic : FontStyle.Regular),
            GraphicsUnit.Pixel);

        public double Measure(string text, double size, bool bold)
        {
            using var font = Font(size, bold);
            return graphics.MeasureString(text, font, PointF.Empty, StringFormat.GenericTypographic).Width;
        }

        public void Text(string text, double x, double y, double size, int color, bool bold)
            => Glyphs(text, x, y, 0, size, color, bold);

        public void RotatedText(string text, double x, double y, double angle, double size, int color, bool bold)
            => Glyphs(text, x, y, angle, size, color, bold, true);

        private void Glyphs(string text, double x, double y, double angle, double size, int color, bool bold,
            bool rotated = false)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }
            using var font = Font(size, bold);
            using var family = font.FontFamily;
            using var path = new GraphicsPath();
            path.AddString(text, family, (int)font.Style, font.Size, new PointF(0, rotated ? (float)(-.7 * size) : 0),
                StringFormat.GenericTypographic);
            using var transform = new Matrix();
            transform.Translate((float)x, (float)y);
            transform.Rotate((float)angle);
            path.Transform(transform);
            Path(path, color);
        }

        public void Line(double x1, double y1, double x2, double y2, int color, double width)
        {
            if (width <= 0)
            {
                return;
            }
            Content.AppendLine(pdf
                ? $"{RGB(color)} RG {N(width)} w {N(x1)} {N(y1)} m {N(x2)} {N(y2)} l S"
                : $"<path stroke=\"#{color & 0xffffff:X6}\" stroke-width=\"{N(width)}\" d=\"M{N(x1)} {N(y1)}L{N(x2)} {N(y2)}\"/>");
        }

        public void Fill(double x, double y, double width, double height, double radius, int color)
        {
            if (width <= 0 || height <= 0)
            {
                return;
            }
            using var path = new GraphicsPath();
            var l = (float)x;
            var t = (float)y;
            var w = (float)width;
            var h = (float)height;
            var d = Math.Min((float)(radius * 2), Math.Min(w, h));
            if (d < .01)
            {
                path.AddRectangle(new RectangleF(l, t, w, h));
            }
            else
            {
                path.AddArc(l, t, d, d, 180, 90);
                path.AddArc(l + w - d, t, d, d, 270, 90);
                path.AddArc(l + w - d, t + h - d, d, d, 0, 90);
                path.AddArc(l, t + h - d, d, d, 90, 90);
                path.CloseFigure();
            }
            Path(path, color);
        }

        public void FillPolygon(IReadOnlyList<(double X, double Y)> vertices, int color, byte opacity)
        {
            if (vertices.Count < 3 || opacity == 0)
            {
                return;
            }
            using var path = new GraphicsPath();
            path.AddPolygon(vertices.Select(p => new PointF((float)p.X, (float)p.Y)).ToArray());
            Path(path, color, opacity);
        }

        public void FillSector(SliceGeometry sector, int color)
        {
            if (sector.Outline != null)
            {
                FillPolygon(sector.Outline, color, 255);
                return;
            }
            var x = (float)sector.X;
            var y = (float)sector.Y;
            var start = (float)sector.StartAngle;
            var sweep = (float)sector.SweepAngle;
            var r = (float)sector.OuterRadius;
            var inner = (float)sector.InnerRadius;
            if (r <= 0 || sweep == 0)
            {
                return;
            }
            using var path = new GraphicsPath();
            path.AddArc(x - r, y - r, r * 2, r * 2, start, sweep);
            if (inner > 0)
            {
                path.AddArc(x - inner, y - inner, inner * 2, inner * 2, start + sweep, -sweep);
            }
            else
            {
                path.AddLine(path.GetLastPoint(), new PointF(x, y));
            }
            path.CloseFigure();
            Path(path, color);
        }

        private void Path(GraphicsPath path, int color, byte alpha = 255)
        {
            if (path.PointCount == 0)
            {
                return;
            }
            if (pdf)
            {
                alphas.Add(alpha);
                Content.Append($"q /A{alpha} gs {RGB(color)} rg ");
            }
            else
            {
                Content.Append($"<path fill=\"#{color & 0xffffff:X6}\" fill-opacity=\"{N(alpha / 255d)}\" fill-rule=\"evenodd\" d=\"");
            }
            var data = path.PathData;
            string XY(int i) => N(data.Points[i].X) + " " + N(data.Points[i].Y);
            for (var i = 0; i < data.Points.Length; i++)
            {
                var kind = data.Types[i] & 7;
                if (kind == 3)
                {
                    var curve = $"{XY(i)} {XY(i + 1)} {XY(i + 2)}";
                    Content.Append(pdf ? curve + " c " : "C" + curve);
                    i += 2;
                }
                else
                {
                    var move = kind == 0;
                    Content.Append(pdf ? XY(i) + (move ? " m " : " l ") : (move ? "M" : "L") + XY(i));
                }
                if ((data.Types[i] & 128) != 0)
                {
                    Content.Append(pdf ? "h " : "Z");
                }
            }
            Content.AppendLine(pdf ? "f* Q" : "\"/>");
        }

        public void PushClip(double x, double y, double width, double height)
        {
            clip++;
            Content.AppendLine(pdf ? $"q {N(x)} {N(y)} {N(width)} {N(height)} re W n" :
                $"<clipPath id=\"c{clip}\"><rect x=\"{N(x)}\" y=\"{N(y)}\" width=\"{N(width)}\" height=\"{N(height)}\"/>" +
                $"</clipPath><g clip-path=\"url(#c{clip})\">");
        }

        public void PopClip() => Content.AppendLine(pdf ? "Q" : "</g>");

        internal byte[] Document(int width, int height)
        {
            // All operators are ASCII. Offsets below are byte positions, including line endings.
            using var output = new MemoryStream();
            void Write(string value)
            {
                var bytes = Encoding.ASCII.GetBytes(value);
                output.Write(bytes, 0, bytes.Length);
            }
            var offsets = new List<long>();
            void Object(string body)
            {
                offsets.Add(output.Position);
                Write($"{offsets.Count} 0 obj\n{body}\nendobj\n");
            }

            Write("%PDF-1.4\n");
            Object("<< /Type /Catalog /Pages 2 0 R >>");
            Object("<< /Type /Pages /Count 1 /Kids [3 0 R] >>");
            var states = string.Join(" ", alphas.Select(a => $"/A{a} << /Type /ExtGState /ca {N(a / 255d)} >>"));
            var pageHeight = N(height * .75);
            Object($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {N(width * .75)} {pageHeight}] " +
                $"/Resources << /ExtGState << {states} >> >> /Contents 4 0 R >>");
            var stream = $"0.75 0 0 -0.75 0 {pageHeight} cm\n{Content}";
            Object($"<< /Length {stream.Length} >>\nstream\n{stream}\nendstream");
            var start = output.Position;
            Write("xref\n0 5\n0000000000 65535 f \n");
            foreach (var offset in offsets)
            {
                Write(offset.ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
            }
            Write($"trailer\n<< /Size 5 /Root 1 0 R >>\nstartxref\n{start}\n%%EOF\n");
            return output.ToArray();
        }
    }
}
