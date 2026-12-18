using System.IO;
using System.Text;
using PdfSharpCore.Pdf;
using PdfSharpCore.Pdf.IO;

namespace LunarisPDF.Services;

public sealed record ExtractedAnnotationItem(
    int PageNumber,
    string Subtype,
    string Author,
    string Subject,
    string Contents,
    string ModifiedDate);

/// <summary>
/// Extracts all PDF annotations (sticky notes, highlights, underlines, free text, stamps, links)
/// and exports a clean Markdown (.md) or CSV (.csv) review summary offline.
/// </summary>
public static class PdfAnnotationExportService
{
    public static List<ExtractedAnnotationItem> ExtractAnnotations(string inputPdfPath)
    {
        var results = new List<ExtractedAnnotationItem>();
        using var doc = PdfReader.Open(inputPdfPath, PdfDocumentOpenMode.ReadOnly);

        for (int i = 0; i < doc.PageCount; i++)
        {
            var page = doc.Pages[i];
            if (page.Annotations == null || page.Annotations.Count == 0) continue;

            for (int a = 0; a < page.Annotations.Count; a++)
            {
                var annot = page.Annotations[a];
                if (annot == null) continue;

                string subtype = annot.Elements.GetName("/Subtype").TrimStart('/');
                if (string.IsNullOrWhiteSpace(subtype)) subtype = "Annotation";
                if (subtype.Equals("Widget", StringComparison.OrdinalIgnoreCase)) continue;

                string author = CleanString(annot.Elements.GetString("/T"));
                string subject = CleanString(annot.Elements.GetString("/Subj"));
                string contents = CleanString(annot.Elements.GetString("/Contents"));
                string modDate = FormatPdfDate(annot.Elements.GetString("/M"));

                if (string.IsNullOrWhiteSpace(contents) && string.IsNullOrWhiteSpace(subject))
                {
                    if (subtype.Equals("Link", StringComparison.OrdinalIgnoreCase))
                        continue;
                    contents = $"({subtype} markup)";
                }

                results.Add(new ExtractedAnnotationItem(i + 1, subtype, author, subject, contents, modDate));
            }
        }

        return results;
    }

    public static int ExportToMarkdown(string inputPdfPath, string outputMdPath)
    {
        var items = ExtractAnnotations(inputPdfPath);
        var sb = new StringBuilder();
        string fileName = Path.GetFileName(inputPdfPath);

        sb.AppendLine($"# Annotation Summary \u2014 {fileName}");
        sb.AppendLine();
        sb.AppendLine($"- **Generated:** {DateTime.Now:yyyy-MM-dd HH:mm} (Lunaris PDF Offline)");
        sb.AppendLine($"- **Total Annotations Found:** {items.Count}");
        sb.AppendLine();

        if (items.Count == 0)
        {
            sb.AppendLine("_No notes, highlights, or review comments were found in this document._");
        }
        else
        {
            foreach (var group in items.GroupBy(x => x.PageNumber).OrderBy(g => g.Key))
            {
                sb.AppendLine($"## Page {group.Key}");
                sb.AppendLine();
                foreach (var item in group)
                {
                    var meta = new List<string> { $"**{item.Subtype}**" };
                    if (!string.IsNullOrWhiteSpace(item.Author)) meta.Add($"by {item.Author}");
                    if (!string.IsNullOrWhiteSpace(item.Subject)) meta.Add($"[{item.Subject}]");
                    if (!string.IsNullOrWhiteSpace(item.ModifiedDate)) meta.Add($"({item.ModifiedDate})");

                    sb.AppendLine($"- {string.Join(" ", meta)}");
                    if (!string.IsNullOrWhiteSpace(item.Contents))
                    {
                        foreach (var line in item.Contents.Replace("\r\n", "\n").Split('\n'))
                            sb.AppendLine($"  > {line.Trim()}");
                    }
                }
                sb.AppendLine();
            }
        }

        File.WriteAllText(outputMdPath, sb.ToString(), Encoding.UTF8);
        return items.Count;
    }

    public static int ExportToCsv(string inputPdfPath, string outputCsvPath)
    {
        var items = ExtractAnnotations(inputPdfPath);
        var sb = new StringBuilder();
        sb.AppendLine("Page,Type,Author,Subject,Modified,Contents");

        foreach (var item in items)
        {
            sb.AppendLine(string.Join(",",
                item.PageNumber,
                CsvEscape(item.Subtype),
                CsvEscape(item.Author),
                CsvEscape(item.Subject),
                CsvEscape(item.ModifiedDate),
                CsvEscape(item.Contents)));
        }

        File.WriteAllText(outputCsvPath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        return items.Count;
    }

    private static string CleanString(string? raw) => (raw ?? string.Empty).Trim();

    private static string FormatPdfDate(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        string s = raw.StartsWith("D:", StringComparison.OrdinalIgnoreCase) ? raw[2..] : raw;
        if (s.Length >= 8)
            return $"{s[..4]}-{s.Substring(4, 2)}-{s.Substring(6, 2)}";
        return s;
    }

    private static string CsvEscape(string s)
    {
        if (string.IsNullOrEmpty(s)) return "\"\"";
        return "\"" + s.Replace("\"", "\"\"").Replace("\r\n", " ").Replace("\n", " ") + "\"";
    }
}
