using System.IO;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;

namespace LunarisPDF.Services;

public sealed class HeaderFooterBatesOptions
{
    public string HeaderLeft { get; init; } = string.Empty;
    public string HeaderCenter { get; init; } = string.Empty;
    public string HeaderRight { get; init; } = string.Empty;
    public string FooterLeft { get; init; } = string.Empty;
    public string FooterCenter { get; init; } = string.Empty;
    public string FooterRight { get; init; } = string.Empty;

    public bool EnableBates { get; init; }
    public string BatesPrefix { get; init; } = "DOC-";
    public int BatesStartNumber { get; init; } = 1;
    public int BatesDigits { get; init; } = 6;
    public string BatesSuffix { get; init; } = string.Empty;
    /// <summary>BottomRight, BottomLeft, TopRight, TopLeft</summary>
    public string BatesCorner { get; init; } = "BottomRight";

    public double FontSize { get; init; } = 9.5;
    public string PageRangeExpression { get; init; } = string.Empty;
}

/// <summary>
/// Applies dynamic Headers, Footers, Bates Numbering, and non-destructive CropBox margin trims offline.
/// </summary>
public static class PdfLayoutService
{
    public static int ApplyHeadersFootersAndBates(string inputPdfPath, string outputPdfPath, HeaderFooterBatesOptions opt)
    {
        using var doc = PdfReader.Open(inputPdfPath, PdfDocumentOpenMode.Modify);
        int total = doc.PageCount;
        var pages = string.IsNullOrWhiteSpace(opt.PageRangeExpression)
            ? Enumerable.Range(1, total).ToList()
            : PdfToolsService.ParsePageRanges(opt.PageRangeExpression, total);

        var font = new XFont("Arial", Math.Clamp(opt.FontSize, 7.0, 18.0), XFontStyle.Regular);
        var batesFont = new XFont("Arial", Math.Clamp(opt.FontSize, 7.0, 18.0), XFontStyle.Bold);
        var brush = new XSolidBrush(XColor.FromArgb(235, 38, 48, 66));
        var batesBrush = new XSolidBrush(XColor.FromArgb(245, 24, 62, 130));

        string fileStem = Path.GetFileNameWithoutExtension(inputPdfPath);
        string today = DateTime.Now.ToString("yyyy-MM-dd");
        int batesSeq = Math.Max(0, opt.BatesStartNumber);
        int digits = Math.Clamp(opt.BatesDigits, 3, 10);

        string Expand(string template, int pageNum) =>
            (template ?? string.Empty)
                .Replace("{page}", pageNum.ToString(), StringComparison.OrdinalIgnoreCase)
                .Replace("{total}", total.ToString(), StringComparison.OrdinalIgnoreCase)
                .Replace("{date}", today, StringComparison.OrdinalIgnoreCase)
                .Replace("{file}", fileStem, StringComparison.OrdinalIgnoreCase);

        foreach (int pNum in pages)
        {
            var page = doc.Pages[pNum - 1];
            double pw = page.Width.Point;
            double ph = page.Height.Point;
            double marginX = 32.0;
            double topY = 18.0;
            double botY = ph - 26.0;
            double usableW = Math.Max(60, pw - marginX * 2);

            using var gfx = XGraphics.FromPdfPage(page);

            if (!string.IsNullOrWhiteSpace(opt.HeaderLeft))
                gfx.DrawString(Expand(opt.HeaderLeft, pNum), font, brush, new XRect(marginX, topY, usableW, 18), XStringFormats.TopLeft);
            if (!string.IsNullOrWhiteSpace(opt.HeaderCenter))
                gfx.DrawString(Expand(opt.HeaderCenter, pNum), font, brush, new XRect(marginX, topY, usableW, 18), XStringFormats.TopCenter);
            if (!string.IsNullOrWhiteSpace(opt.HeaderRight))
                gfx.DrawString(Expand(opt.HeaderRight, pNum), font, brush, new XRect(marginX, topY, usableW, 18), XStringFormats.TopRight);

            if (!string.IsNullOrWhiteSpace(opt.FooterLeft))
                gfx.DrawString(Expand(opt.FooterLeft, pNum), font, brush, new XRect(marginX, botY, usableW, 18), XStringFormats.TopLeft);
            if (!string.IsNullOrWhiteSpace(opt.FooterCenter))
                gfx.DrawString(Expand(opt.FooterCenter, pNum), font, brush, new XRect(marginX, botY, usableW, 18), XStringFormats.TopCenter);
            if (!string.IsNullOrWhiteSpace(opt.FooterRight))
                gfx.DrawString(Expand(opt.FooterRight, pNum), font, brush, new XRect(marginX, botY, usableW, 18), XStringFormats.TopRight);

            if (opt.EnableBates)
            {
                string bates = $"{opt.BatesPrefix}{batesSeq.ToString().PadLeft(digits, '0')}{opt.BatesSuffix}";
                batesSeq++;

                var (by, fmt) = opt.BatesCorner switch
                {
                    "TopLeft" => (topY, XStringFormats.TopLeft),
                    "TopRight" => (topY, XStringFormats.TopRight),
                    "BottomLeft" => (botY, XStringFormats.TopLeft),
                    _ => (botY, XStringFormats.TopRight)
                };
                gfx.DrawString(bates, batesFont, batesBrush, new XRect(marginX, by, usableW, 18), fmt);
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
        return pages.Count;
    }

    public static int CropMargins(
        string inputPdfPath,
        string outputPdfPath,
        double topPt,
        double bottomPt,
        double leftPt,
        double rightPt,
        string pageRangeExpression)
    {
        using var doc = PdfReader.Open(inputPdfPath, PdfDocumentOpenMode.Modify);
        int total = doc.PageCount;
        var pages = string.IsNullOrWhiteSpace(pageRangeExpression)
            ? Enumerable.Range(1, total).ToList()
            : PdfToolsService.ParsePageRanges(pageRangeExpression, total);

        foreach (int pNum in pages)
        {
            var page = doc.Pages[pNum - 1];
            var box = page.CropBox.IsEmpty ? page.MediaBox : page.CropBox;

            double x1 = box.X1 + Math.Max(0, leftPt);
            double y1 = box.Y1 + Math.Max(0, bottomPt);
            double x2 = box.X2 - Math.Max(0, rightPt);
            double y2 = box.Y2 - Math.Max(0, topPt);

            if (x2 - x1 < 72.0)
            {
                double mid = (box.X1 + box.X2) * 0.5;
                x1 = mid - 36.0;
                x2 = mid + 36.0;
            }
            if (y2 - y1 < 72.0)
            {
                double mid = (box.Y1 + box.Y2) * 0.5;
                y1 = mid - 36.0;
                y2 = mid + 36.0;
            }

            page.CropBox = new PdfRectangle(new XPoint(x1, y1), new XPoint(x2, y2));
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
        return pages.Count;
    }
}
