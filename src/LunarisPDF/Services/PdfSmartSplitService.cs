using System.IO;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;

namespace LunarisPDF.Services;

public sealed record SmartSplitResult(int FilesCreated, string OutputDirectory, List<string> CreatedFiles);

/// <summary>
/// Splits a PDF cleanly by fixed page chunks, by top-level Bookmarks / Table of Contents,
/// or into individual single-page PDFs without modifying the source file.
/// </summary>
public static class PdfSmartSplitService
{
    public static SmartSplitResult SplitEveryNPages(string inputPdfPath, string outputDirectory, int pagesPerFile)
    {
        int chunk = Math.Max(1, pagesPerFile);
        Directory.CreateDirectory(outputDirectory);
        string stem = Path.GetFileNameWithoutExtension(inputPdfPath);
        var created = new List<string>();

        using var src = PdfReader.Open(inputPdfPath, PdfDocumentOpenMode.Import);
        int total = src.PageCount;
        int part = 1;

        for (int start = 0; start < total; start += chunk)
        {
            int end = Math.Min(total - 1, start + chunk - 1);
            using var outDoc = new PdfDocument();
            for (int p = start; p <= end; p++)
                outDoc.AddPage(src.Pages[p]);

            string outPath = Path.Combine(outputDirectory, $"{stem}_Part{part:D2}_p{start + 1}-{end + 1}.pdf");
            outDoc.Save(outPath);
            created.Add(outPath);
            part++;
        }

        return new SmartSplitResult(created.Count, outputDirectory, created);
    }

    public static SmartSplitResult SplitByTopLevelBookmarks(string inputPdfPath, string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);
        using var src = PdfReader.Open(inputPdfPath, PdfDocumentOpenMode.Import);
        int total = src.PageCount;

        var outline = PdfOutlineService.ExtractOutline(inputPdfPath, total)
            .Where(o => o.Depth == 0)
            .OrderBy(o => o.PageNumber)
            .ToList();

        if (outline.Count == 0)
            throw new InvalidOperationException("This PDF has no top-level Bookmarks / Table of Contents to split by. Try 'Split Every N Pages' instead.");

        var created = new List<string>();
        for (int i = 0; i < outline.Count; i++)
        {
            int startPage = Math.Clamp(outline[i].PageNumber, 1, total);
            int endPage = (i + 1 < outline.Count)
                ? Math.Clamp(outline[i + 1].PageNumber - 1, startPage, total)
                : total;

            using var outDoc = new PdfDocument();
            for (int p = startPage; p <= endPage; p++)
                outDoc.AddPage(src.Pages[p - 1]);

            string safeTitle = SanitizeFileName(outline[i].Title);
            string outPath = Path.Combine(outputDirectory, $"{i + 1:D2}_{safeTitle}.pdf");
            outDoc.Save(outPath);
            created.Add(outPath);
        }

        return new SmartSplitResult(created.Count, outputDirectory, created);
    }

    public static SmartSplitResult SplitIntoSinglePages(string inputPdfPath, string outputDirectory) =>
        SplitEveryNPages(inputPdfPath, outputDirectory, 1);

    private static string SanitizeFileName(string name)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        string cleaned = new string((name ?? "Section").Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();
        if (cleaned.Length > 48) cleaned = cleaned[..48].Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "Section" : cleaned;
    }
}
