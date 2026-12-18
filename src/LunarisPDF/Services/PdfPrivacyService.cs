using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using Docnet.Core;
using Docnet.Core.Models;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;

namespace LunarisPDF.Services;

public sealed class PdfPrivacyReport
{
    public string Title { get; init; } = string.Empty;
    public string Author { get; init; } = string.Empty;
    public string Subject { get; init; } = string.Empty;
    public string Keywords { get; init; } = string.Empty;
    public string Creator { get; init; } = string.Empty;
    public string Producer { get; init; } = string.Empty;
    public string CreationDate { get; init; } = string.Empty;
    public bool HasXmpMetadata { get; init; }
    public bool HasActiveScriptsOrActions { get; init; }
    public bool HasEmbeddedFiles { get; init; }
    public List<string> SignatureFieldNames { get; init; } = new();
}

/// <summary>
/// Inspects hidden PDF metadata, active script triggers, and signature fields offline;
/// strips identifying metadata or produces a clean static archival PDF.
/// </summary>
public static class PdfPrivacyService
{
    public static PdfPrivacyReport Inspect(string pdfPath)
    {
        using var doc = PdfReader.Open(pdfPath, PdfDocumentOpenMode.ReadOnly);
        var cat = doc.Internals.Catalog.Elements;

        bool hasXmp = cat.ContainsKey("/Metadata");
        bool hasScripts = cat.ContainsKey("/OpenAction") || cat.ContainsKey("/AA") || cat.ContainsKey("/JavaScript");
        bool hasEmbedded = false;

        if (cat.GetDictionary("/Names") is { } namesDict)
        {
            if (namesDict.Elements.ContainsKey("/JavaScript")) hasScripts = true;
            if (namesDict.Elements.ContainsKey("/EmbeddedFiles")) hasEmbedded = true;
        }

        var sigFields = new List<string>();
        try
        {
            if (doc.AcroForm?.Fields != null)
            {
                int count = doc.AcroForm.Fields.Count();
                for (int i = 0; i < count; i++)
                {
                    var f = doc.AcroForm.Fields[i];
                    if (f != null && string.Equals(f.Elements.GetName("/FT"), "/Sig", StringComparison.OrdinalIgnoreCase))
                    {
                        sigFields.Add(string.IsNullOrWhiteSpace(f.Name) ? $"SignatureField_{i + 1}" : f.Name);
                    }
                }
            }
        }
        catch { }

        return new PdfPrivacyReport
        {
            Title = doc.Info.Title ?? string.Empty,
            Author = doc.Info.Author ?? string.Empty,
            Subject = doc.Info.Subject ?? string.Empty,
            Keywords = doc.Info.Keywords ?? string.Empty,
            Creator = doc.Info.Creator ?? string.Empty,
            Producer = doc.Info.Producer ?? string.Empty,
            CreationDate = doc.Info.CreationDate == DateTime.MinValue ? "(none)" : doc.Info.CreationDate.ToString("yyyy-MM-dd HH:mm"),
            HasXmpMetadata = hasXmp,
            HasActiveScriptsOrActions = hasScripts,
            HasEmbeddedFiles = hasEmbedded,
            SignatureFieldNames = sigFields
        };
    }

    public static void SanitizeMetadata(string inputPdfPath, string outputPdfPath, bool clearTitle, bool stripActions)
    {
        using var doc = PdfReader.Open(inputPdfPath, PdfDocumentOpenMode.Modify);
        if (clearTitle) doc.Info.Title = string.Empty;
        doc.Info.Author = string.Empty;
        doc.Info.Subject = string.Empty;
        doc.Info.Keywords = string.Empty;
        doc.Info.Creator = string.Empty;

        var cat = doc.Internals.Catalog.Elements;
        cat.Remove("/Metadata");

        if (stripActions)
        {
            cat.Remove("/OpenAction");
            cat.Remove("/AA");
            cat.Remove("/JavaScript");
            if (cat.GetDictionary("/Names") is { } namesDict)
            {
                namesDict.Elements.Remove("/JavaScript");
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

    /// <summary>
    /// Creates a clean static archival PDF (zero scripts, zero hidden layers, zero author metadata)
    /// by rasterizing pages cleanly at 150 DPI.
    /// </summary>
    public static int CreateCleanArchivalPdf(string inputPdfPath, string outputPdfPath)
    {
        using var reader = DocLib.Instance.GetDocReader(inputPdfPath, new PageDimensions(1240, 1754));
        int count = reader.GetPageCount();
        using var outDoc = new PdfDocument();
        outDoc.Info.Title = Path.GetFileNameWithoutExtension(outputPdfPath);
        outDoc.Info.Creator = "Lunaris PDF Archival Export";

        for (int i = 0; i < count; i++)
        {
            using var pageReader = reader.GetPageReader(i);
            byte[] bgra = pageReader.GetImage();
            int w = pageReader.GetPageWidth();
            int h = pageReader.GetPageHeight();

            byte[] pngBytes;
            using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                Marshal.Copy(bgra, 0, data.Scan0, bgra.Length);
                bmp.UnlockBits(data);
                using var ms = new MemoryStream();
                bmp.Save(ms, ImageFormat.Png);
                pngBytes = ms.ToArray();
            }

            var page = outDoc.AddPage();
            page.Width = XUnit.FromPoint(w * 72.0 / 150.0);
            page.Height = XUnit.FromPoint(h * 72.0 / 150.0);
            using var gfx = XGraphics.FromPdfPage(page);
            using var xImg = XImage.FromStream(() => new MemoryStream(pngBytes));
            gfx.DrawImage(xImg, 0, 0, page.Width.Point, page.Height.Point);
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
        return count;
    }
}
