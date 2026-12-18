using System.IO;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using Docnet.Core;
using Docnet.Core.Models;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;

namespace LunarisPDF.Services;

public sealed class PdfOcrService
{
    public static IReadOnlyList<(string Tag, string DisplayName)> GetAvailableOcrLanguages()
    {
        var list = new List<(string Tag, string DisplayName)>();
        try
        {
            foreach (var lang in OcrEngine.AvailableRecognizerLanguages)
            {
                list.Add((lang.LanguageTag, $"{lang.DisplayName} ({lang.LanguageTag})"));
            }
        }
        catch
        {
            // Ignore on systems without WinRT OCR packs
        }
        return list;
    }

    private static OcrEngine CreateEngine(string? languageTag)
    {
        OcrEngine? engine = null;
        if (!string.IsNullOrWhiteSpace(languageTag))
        {
            try
            {
                var lang = new Language(languageTag);
                if (OcrEngine.IsLanguageSupported(lang))
                    engine = OcrEngine.TryCreateFromLanguage(lang);
            }
            catch
            {
                // Fall back to user profile language
            }
        }

        engine ??= OcrEngine.TryCreateFromUserProfileLanguages();
        if (engine == null)
            throw new InvalidOperationException("No Windows OCR language pack is enabled on this PC. Enable an English/local language pack in Windows Settings -> Time & Language.");
        return engine;
    }

    /// <summary>
    /// Runs 100% offline Windows built-in OCR on a scanned PDF and injects an invisible,
    /// word-positioned selectable text layer directly onto the original pages so visual
    /// fidelity is preserved while enabling Ctrl+F search and drag-copy.
    /// </summary>
    public async Task<(string ExtractedText, int PagesProcessed, int WordsIndexed)> RunSearchablePdfOcrAsync(
        string inputPdfPath,
        string outputPdfPath,
        string? outputTxtPath = null,
        string? languageTag = null,
        IProgress<(int Current, int Total)>? progress = null)
    {
        var engine = CreateEngine(languageTag);
        var fullText = new StringBuilder();
        int totalWords = 0;

        using var docReader = DocLib.Instance.GetDocReader(inputPdfPath, new PageDimensions(1654, 2339));
        int count = docReader.GetPageCount();

        using var pdfDoc = PdfReader.Open(inputPdfPath, PdfDocumentOpenMode.Modify);
        int pageCount = Math.Min(count, pdfDoc.PageCount);

        // Transparent brush keeps original scanned visuals 100% intact while embedding searchable text.
        var invisibleBrush = new XSolidBrush(XColor.FromArgb(0, 0, 0, 0));

        for (int i = 0; i < pageCount; i++)
        {
            progress?.Report((i + 1, pageCount));

            using var pageReader = docReader.GetPageReader(i);
            byte[] bgra = pageReader.GetImage();
            int imgW = Math.Max(1, pageReader.GetPageWidth());
            int imgH = Math.Max(1, pageReader.GetPageHeight());

            using var softwareBitmap = new SoftwareBitmap(BitmapPixelFormat.Bgra8, imgW, imgH, BitmapAlphaMode.Premultiplied);
            softwareBitmap.CopyFromBuffer(bgra.AsBuffer());

            var result = await engine.RecognizeAsync(softwareBitmap);
            string pageText = string.Join(Environment.NewLine, result.Lines.Select(l => l.Text));

            fullText.AppendLine($"=== Page {i + 1} ===");
            fullText.AppendLine(pageText);
            fullText.AppendLine();

            var pdfPage = pdfDoc.Pages[i];
            double pw = pdfPage.Width.Point;
            double ph = pdfPage.Height.Point;
            double scaleX = pw / imgW;
            double scaleY = ph / imgH;

            using var gfx = XGraphics.FromPdfPage(pdfPage, XGraphicsPdfPageOptions.Append);
            foreach (var line in result.Lines)
            {
                foreach (var word in line.Words)
                {
                    if (string.IsNullOrWhiteSpace(word.Text)) continue;

                    var rect = word.BoundingRect;
                    double x = Math.Clamp(rect.X * scaleX, 0, pw);
                    double y = Math.Clamp(rect.Y * scaleY, 0, ph);
                    double w = Math.Max(4.0, rect.Width * scaleX);
                    double h = Math.Max(5.0, rect.Height * scaleY);
                    double fontSize = Math.Clamp(h * 0.85, 5.0, 48.0);

                    var font = new XFont("Arial", fontSize, XFontStyle.Regular);
                    gfx.DrawString(word.Text + " ", font, invisibleBrush, new XRect(x, y, w + 8, h + 4), XStringFormats.TopLeft);
                    totalWords++;
                }
            }
        }

        string textOutput = fullText.ToString();
        if (!string.IsNullOrWhiteSpace(outputTxtPath))
            File.WriteAllText(outputTxtPath, textOutput, Encoding.UTF8);

        string tmp = SecurityService.CreatePrivateTempPdfPath();
        try
        {
            pdfDoc.Options.FlateEncodeMode = PdfFlateEncodeMode.BestCompression;
            pdfDoc.Save(tmp);
            SecurityService.AtomicReplaceFile(tmp, outputPdfPath);
        }
        finally
        {
            SecurityService.SafeDeleteFile(tmp);
        }

        return (textOutput, pageCount, totalWords);
    }

    /// <summary>
    /// Runs 100% offline Windows built-in OCR on a scanned PDF and outputs both plain editable text PDF and a .txt file.
    /// </summary>
    public async Task<(string ExtractedText, int PagesProcessed)> RunOfflineOcrToEditablePdfAsync(
        string inputPdfPath,
        string outputEditablePdfPath,
        string outputTxtPath,
        string? languageTag = null,
        IProgress<(int Current, int Total)>? progress = null)
    {
        var engine = CreateEngine(languageTag);

        var fullText = new StringBuilder();
        using var docReader = DocLib.Instance.GetDocReader(inputPdfPath, new PageDimensions(1654, 2339));
        int count = docReader.GetPageCount();

        using var outPdf = new PdfDocument();
        outPdf.Info.Creator = "Lunaris PDF Offline OCR (Blue Moon Foundation)";
        var font = new XFont("Arial", 10.5, XFontStyle.Regular);

        for (int i = 0; i < count; i++)
        {
            progress?.Report((i + 1, count));

            using var pageReader = docReader.GetPageReader(i);
            byte[] bgra = pageReader.GetImage();
            int w = pageReader.GetPageWidth();
            int h = pageReader.GetPageHeight();

            using var softwareBitmap = new SoftwareBitmap(BitmapPixelFormat.Bgra8, w, h, BitmapAlphaMode.Premultiplied);
            softwareBitmap.CopyFromBuffer(bgra.AsBuffer());

            var result = await engine.RecognizeAsync(softwareBitmap);
            string pageText = string.Join(Environment.NewLine, result.Lines.Select(l => l.Text));

            fullText.AppendLine($"=== Page {i + 1} ===");
            fullText.AppendLine(pageText);
            fullText.AppendLine();

            var pdfPage = outPdf.AddPage();
            using var gfx = XGraphics.FromPdfPage(pdfPage);
            double y = 42;
            foreach (var line in result.Lines)
            {
                if (y > pdfPage.Height - 40) break;
                gfx.DrawString(line.Text, font, XBrushes.Black, new XRect(42, y, pdfPage.Width - 84, 18), XStringFormats.TopLeft);
                y += 16;
            }
        }

        string textOutput = fullText.ToString();
        if (!string.IsNullOrWhiteSpace(outputTxtPath))
            File.WriteAllText(outputTxtPath, textOutput, Encoding.UTF8);

        string tmp = SecurityService.CreatePrivateTempPdfPath();
        try
        {
            outPdf.Save(tmp);
            SecurityService.AtomicReplaceFile(tmp, outputEditablePdfPath);
        }
        finally
        {
            SecurityService.SafeDeleteFile(tmp);
        }

        return (textOutput, count);
    }
}
