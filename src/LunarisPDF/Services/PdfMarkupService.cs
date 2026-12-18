using System.IO;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf.IO;

namespace LunarisPDF.Services;

public enum MarkupToolKind
{
    FreehandPen,
    Arrow,
    Rectangle,
    Highlight,
    Underline,
    Strikethrough
}

public sealed class MarkupStrokeItem
{
    public MarkupToolKind Tool { get; init; }
    public byte Alpha { get; init; } = 255;
    public byte R { get; init; } = 37;
    public byte G { get; init; } = 99;
    public byte B { get; init; } = 235;
    public double StrokeWidthPt { get; init; } = 2.5;
    /// <summary>Normalized [0..1] page coordinates (origin top-left).</summary>
    public List<(double X, double Y)> Points { get; init; } = new();
}

/// <summary>
/// Commits vector freehand ink, arrows, rectangles, highlights, underlines, and strikethroughs
/// directly onto a PDF page using PdfSharpCore with atomic file replacement.
/// </summary>
public static class PdfMarkupService
{
    public static void ApplyMarkupToPage(
        string inputPdfPath,
        int pageNumberOneBased,
        IReadOnlyList<MarkupStrokeItem> strokes,
        string outputPdfPath)
    {
        if (strokes == null || strokes.Count == 0)
            throw new InvalidOperationException("No markup strokes to apply.");

        using var doc = PdfReader.Open(inputPdfPath, PdfDocumentOpenMode.Modify);
        int idx = Math.Clamp(pageNumberOneBased - 1, 0, doc.PageCount - 1);
        var page = doc.Pages[idx];
        double pw = page.Width.Point;
        double ph = page.Height.Point;

        using (var gfx = XGraphics.FromPdfPage(page))
        {
            foreach (var item in strokes)
            {
                if (item.Points.Count < 2) continue;

                var color = XColor.FromArgb(item.Alpha, item.R, item.G, item.B);
                double width = Math.Clamp(item.StrokeWidthPt, 0.75, 24.0);

                switch (item.Tool)
                {
                    case MarkupToolKind.FreehandPen:
                    {
                        var pen = new XPen(color, width)
                        {
                            LineCap = XLineCap.Round,
                            LineJoin = XLineJoin.Round
                        };
                        var pts = item.Points.Select(p => new XPoint(p.X * pw, p.Y * ph)).ToArray();
                        gfx.DrawLines(pen, pts);
                        break;
                    }

                    case MarkupToolKind.Rectangle:
                    {
                        var p0 = item.Points[0];
                        var p1 = item.Points[^1];
                        double x = Math.Min(p0.X, p1.X) * pw;
                        double y = Math.Min(p0.Y, p1.Y) * ph;
                        double w = Math.Abs(p1.X - p0.X) * pw;
                        double h = Math.Abs(p1.Y - p0.Y) * ph;
                        if (w > 1 && h > 1)
                        {
                            var pen = new XPen(color, width) { LineJoin = XLineJoin.Round };
                            gfx.DrawRectangle(pen, x, y, w, h);
                        }
                        break;
                    }

                    case MarkupToolKind.Highlight:
                    {
                        var p0 = item.Points[0];
                        var p1 = item.Points[^1];
                        double x = Math.Min(p0.X, p1.X) * pw;
                        double y = Math.Min(p0.Y, p1.Y) * ph;
                        double w = Math.Abs(p1.X - p0.X) * pw;
                        double h = Math.Max(10.0, Math.Abs(p1.Y - p0.Y) * ph);
                        if (w > 1)
                        {
                            var hiColor = XColor.FromArgb(95, item.R, item.G, item.B);
                            gfx.DrawRectangle(new XSolidBrush(hiColor), x, y, w, h);
                        }
                        break;
                    }

                    case MarkupToolKind.Underline:
                    case MarkupToolKind.Strikethrough:
                    {
                        var p0 = item.Points[0];
                        var p1 = item.Points[^1];
                        double x1 = Math.Min(p0.X, p1.X) * pw;
                        double x2 = Math.Max(p0.X, p1.X) * pw;
                        double y = item.Tool == MarkupToolKind.Underline
                            ? Math.Max(p0.Y, p1.Y) * ph
                            : ((p0.Y + p1.Y) * 0.5) * ph;
                        var pen = new XPen(color, Math.Max(1.4, width * 0.7)) { LineCap = XLineCap.Round };
                        gfx.DrawLine(pen, x1, y, x2, y);
                        break;
                    }

                    case MarkupToolKind.Arrow:
                    {
                        var p0 = item.Points[0];
                        var p1 = item.Points[^1];
                        double x1 = p0.X * pw, y1 = p0.Y * ph;
                        double x2 = p1.X * pw, y2 = p1.Y * ph;
                        double dx = x2 - x1, dy = y2 - y1;
                        double len = Math.Sqrt(dx * dx + dy * dy);
                        if (len < 2) break;

                        var pen = new XPen(color, width) { LineCap = XLineCap.Round };
                        gfx.DrawLine(pen, x1, y1, x2, y2);

                        double headLen = Math.Clamp(width * 4.2, 9.0, 22.0);
                        double angle = Math.Atan2(dy, dx);
                        double a1 = angle + Math.PI * 0.82;
                        double a2 = angle - Math.PI * 0.82;
                        var head = new[]
                        {
                            new XPoint(x2, y2),
                            new XPoint(x2 + headLen * Math.Cos(a1), y2 + headLen * Math.Sin(a1)),
                            new XPoint(x2 + headLen * Math.Cos(a2), y2 + headLen * Math.Sin(a2))
                        };
                        gfx.DrawPolygon(new XSolidBrush(color), head, XFillMode.Winding);
                        break;
                    }
                }
            }
        }

        string tmp = SecurityService.CreatePrivateTempPdfPath();
        try
        {
            doc.Save(tmp);
            SecurityService.AtomicReplaceFile(tmp, outputPdfPath);
        }
        finally
        {
            SecurityService.SafeDeleteFile(tmp);
        }
    }
}
