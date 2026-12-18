using System.IO;
using System.Text;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using UglyToad.PdfPig.Content;

namespace LunarisPDF.Services;

public enum BookletLayoutMode
{
    TwoUpLandscape,
    FourUpGrid,
    SaddleStitchBooklet
}

/// <summary>
/// Exports structured Markdown (.md) from PDFs via PdfPig typography analysis,
/// and creates vector N-Up / Saddle-Stitch Booklet PDFs via PdfSharpCore XPdfForm.
/// </summary>
public static class PdfMarkdownAndBookletService
{
    public static int ExportPdfToMarkdown(string inputPdfPath, string outputMarkdownPath)
    {
        var sb = new StringBuilder();
        string title = Path.GetFileNameWithoutExtension(inputPdfPath);
        sb.AppendLine($"# {title}");
        sb.AppendLine();

        using var doc = UglyToad.PdfPig.PdfDocument.Open(inputPdfPath);
        int pageCount = doc.NumberOfPages;

        // Compute median body font size from first few pages
        var sampleSizes = new List<double>();
        for (int p = 1; p <= Math.Min(pageCount, 5); p++)
        {
            foreach (var w in doc.GetPage(p).GetWords())
            {
                if (w.Letters.Count > 0)
                    sampleSizes.Add(w.Letters[0].PointSize);
            }
        }
        sampleSizes.Sort();
        double bodySize = sampleSizes.Count > 0 ? sampleSizes[sampleSizes.Count / 2] : 11.0;

        for (int p = 1; p <= pageCount; p++)
        {
            if (p > 1)
            {
                sb.AppendLine();
                sb.AppendLine($"<!-- Page {p} -->");
                sb.AppendLine();
            }

            var words = doc.GetPage(p).GetWords().ToList();
            if (words.Count == 0) continue;

            // Group words into visual lines (top-to-bottom, left-to-right)
            var lines = new List<List<Word>>();
            foreach (var word in words.OrderByDescending(w => Math.Round(w.BoundingBox.Bottom / 3.5)).ThenBy(w => w.BoundingBox.Left))
            {
                var target = lines.FirstOrDefault(l => Math.Abs(l[0].BoundingBox.Bottom - word.BoundingBox.Bottom) <= 4.0);
                if (target != null) target.Add(word);
                else lines.Add(new List<Word> { word });
            }

            foreach (var line in lines.OrderByDescending(l => l[0].BoundingBox.Bottom))
            {
                var ordered = line.OrderBy(w => w.BoundingBox.Left).ToList();
                string text = string.Join(" ", ordered.Select(w => w.Text)).Trim();
                if (string.IsNullOrWhiteSpace(text)) continue;

                double lineFontSize = ordered
                    .Where(w => w.Letters.Count > 0)
                    .Select(w => w.Letters[0].PointSize)
                    .DefaultIfEmpty(bodySize)
                    .Average();

                if (text.StartsWith("\u2022") || text.StartsWith("\u25AA") || text.StartsWith("- "))
                {
                    string item = text.TrimStart('\u2022', '\u25AA', '-', ' ');
                    sb.AppendLine($"- {item}");
                }
                else if (lineFontSize >= bodySize * 1.45 && text.Length <= 110)
                {
                    sb.AppendLine();
                    sb.AppendLine($"## {text}");
                    sb.AppendLine();
                }
                else if (lineFontSize >= bodySize * 1.22 && text.Length <= 110)
                {
                    sb.AppendLine();
                    sb.AppendLine($"### {text}");
                    sb.AppendLine();
                }
                else
                {
                    sb.AppendLine(text);
                }
            }
        }

        File.WriteAllText(outputMarkdownPath, sb.ToString(), new UTF8Encoding(false));
        return pageCount;
    }

    public static int CreateBookletOrNUpPdf(string inputPdfPath, string outputPdfPath, BookletLayoutMode mode, bool drawPageBorders)
    {
        using var form = XPdfForm.FromFile(inputPdfPath);
        int srcPages = form.PageCount;
        if (srcPages <= 0) throw new InvalidOperationException("Source PDF has no pages.");

        using var outDoc = new PdfDocument();
        outDoc.Info.Title = $"{Path.GetFileNameWithoutExtension(inputPdfPath)} ({mode})";
        outDoc.Info.Creator = "Lunaris PDF Booklet & N-Up Engine";

        var borderPen = new XPen(XColor.FromArgb(140, 148, 163, 184), 0.75);
        int sheetsCreated = 0;

        void DrawSlot(XGraphics gfx, int oneBasedPage, XRect slot)
        {
            if (oneBasedPage < 1 || oneBasedPage > srcPages) return;
            form.PageNumber = oneBasedPage;
            double fw = form.PointWidth;
            double fh = form.PointHeight;
            if (fw <= 0 || fh <= 0) return;

            double scale = Math.Min(slot.Width / fw, slot.Height / fh);
            double dw = fw * scale;
            double dh = fh * scale;
            double dx = slot.X + (slot.Width - dw) * 0.5;
            double dy = slot.Y + (slot.Height - dh) * 0.5;
            gfx.DrawImage(form, new XRect(dx, dy, dw, dh));
            if (drawPageBorders)
                gfx.DrawRectangle(borderPen, dx, dy, dw, dh);
        }

        if (mode == BookletLayoutMode.TwoUpLandscape)
        {
            for (int p = 1; p <= srcPages; p += 2)
            {
                var sheet = outDoc.AddPage();
                sheet.Size = PdfSharpCore.PageSize.A4;
                sheet.Orientation = PdfSharpCore.PageOrientation.Landscape;
                double m = 18.0, gap = 12.0;
                double sw = (sheet.Width.Point - m * 2 - gap) * 0.5;
                double sh = sheet.Height.Point - m * 2;
                using var gfx = XGraphics.FromPdfPage(sheet);
                DrawSlot(gfx, p, new XRect(m, m, sw, sh));
                DrawSlot(gfx, p + 1, new XRect(m + sw + gap, m, sw, sh));
                sheetsCreated++;
            }
        }
        else if (mode == BookletLayoutMode.FourUpGrid)
        {
            for (int p = 1; p <= srcPages; p += 4)
            {
                var sheet = outDoc.AddPage();
                sheet.Size = PdfSharpCore.PageSize.A4;
                sheet.Orientation = PdfSharpCore.PageOrientation.Portrait;
                double m = 18.0, gap = 10.0;
                double sw = (sheet.Width.Point - m * 2 - gap) * 0.5;
                double sh = (sheet.Height.Point - m * 2 - gap) * 0.5;
                using var gfx = XGraphics.FromPdfPage(sheet);
                DrawSlot(gfx, p, new XRect(m, m, sw, sh));
                DrawSlot(gfx, p + 1, new XRect(m + sw + gap, m, sw, sh));
                DrawSlot(gfx, p + 2, new XRect(m, m + sh + gap, sw, sh));
                DrawSlot(gfx, p + 3, new XRect(m + sw + gap, m + sh + gap, sw, sh));
                sheetsCreated++;
            }
        }
        else
        {
            // Saddle-Stitch Booklet: pad to multiple of 4, pair [N, 1], [2, N-1], [N-2, 3], [4, N-3]...
            int padded = ((srcPages + 3) / 4) * 4;
            int low = 1;
            int high = padded;
            bool frontSide = true;
            while (low < high)
            {
                var sheet = outDoc.AddPage();
                sheet.Size = PdfSharpCore.PageSize.A4;
                sheet.Orientation = PdfSharpCore.PageOrientation.Landscape;
                double m = 14.0, gap = 8.0;
                double sw = (sheet.Width.Point - m * 2 - gap) * 0.5;
                double sh = sheet.Height.Point - m * 2;
                using var gfx = XGraphics.FromPdfPage(sheet);
                int leftPage = frontSide ? high : low;
                int rightPage = frontSide ? low : high;
                DrawSlot(gfx, leftPage, new XRect(m, m, sw, sh));
                DrawSlot(gfx, rightPage, new XRect(m + sw + gap, m, sw, sh));
                low++;
                high--;
                frontSide = !frontSide;
                sheetsCreated++;
            }
        }

        string tmp = SecurityService.CreatePrivateTempPdfPath();
        try
        {
            outDoc.Save(tmp);
            SecurityService.AtomicReplaceFile(tmp, outputPdfPath);
        }
        finally
        {
            SecurityService.SafeDeleteFile(tmp);
        }
        return sheetsCreated;
    }
}
