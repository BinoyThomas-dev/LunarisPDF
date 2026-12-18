using System.IO;
using System.Windows;

namespace LunarisPDF.Services;

/// <summary>
/// Executes headless CLI, Windows Explorer right-click quick actions, and MS Office Ribbon exports.
/// Supported flags: --compress, --split, --ocr, --to-markdown, --export-annotations, --privacy-scrub, --merge, --silent.
/// </summary>
public static class CliCommandService
{
    public static bool IsCliInvocation(string[] args)
    {
        if (args == null || args.Length == 0) return false;
        return args.Any(a =>
            a.Equals("--compress", StringComparison.OrdinalIgnoreCase) ||
            a.Equals("--split", StringComparison.OrdinalIgnoreCase) ||
            a.Equals("--ocr", StringComparison.OrdinalIgnoreCase) ||
            a.Equals("--to-markdown", StringComparison.OrdinalIgnoreCase) ||
            a.Equals("--export-annotations", StringComparison.OrdinalIgnoreCase) ||
            a.Equals("--privacy-scrub", StringComparison.OrdinalIgnoreCase) ||
            a.Equals("--merge", StringComparison.OrdinalIgnoreCase));
    }

    public static async Task<int> ExecuteAsync(string[] args)
    {
        bool silent = args.Any(a => a.Equals("--silent", StringComparison.OrdinalIgnoreCase));
        var cleanArgs = args.Where(a => !a.Equals("--silent", StringComparison.OrdinalIgnoreCase)).ToList();
        if (cleanArgs.Count < 2) return 1;

        string cmd = cleanArgs[0].ToLowerInvariant();
        string primaryInput = cleanArgs[1];

        try
        {
            switch (cmd)
            {
                case "--compress":
                {
                    if (!File.Exists(primaryInput)) return 2;
                    string dir = Path.GetDirectoryName(primaryInput) ?? Environment.CurrentDirectory;
                    string stem = Path.GetFileNameWithoutExtension(primaryInput);
                    string outPath = Path.Combine(dir, $"{stem}_compressed.pdf");
                    var res = new PdfOptimizerService().Optimize(primaryInput, outPath, OptimizationPreset.LosslessStructural);
                    if (!silent)
                        System.Windows.MessageBox.Show($"Compressed PDF saved:\n{outPath}\n\nSaved {res.SavingsPercent:F1}%.", "Lunaris PDF Quick Compress", MessageBoxButton.OK, MessageBoxImage.Information);
                    return 0;
                }

                case "--split":
                {
                    if (!File.Exists(primaryInput)) return 2;
                    string dir = Path.GetDirectoryName(primaryInput) ?? Environment.CurrentDirectory;
                    string stem = Path.GetFileNameWithoutExtension(primaryInput);
                    string outDir = Path.Combine(dir, $"{stem}_pages");
                    var res = PdfSmartSplitService.SplitIntoSinglePages(primaryInput, outDir);
                    if (!silent)
                        System.Windows.MessageBox.Show($"Split into {res.FilesCreated} page file(s) in:\n{res.OutputDirectory}", "Lunaris PDF Quick Split", MessageBoxButton.OK, MessageBoxImage.Information);
                    return 0;
                }

                case "--ocr":
                {
                    if (!File.Exists(primaryInput)) return 2;
                    string dir = Path.GetDirectoryName(primaryInput) ?? Environment.CurrentDirectory;
                    string stem = Path.GetFileNameWithoutExtension(primaryInput);
                    string outPath = Path.Combine(dir, $"{stem}_searchable.pdf");
                    var ocr = new PdfOcrService();
                    var (_, pages, words) = await ocr.RunSearchablePdfOcrAsync(primaryInput, outPath);
                    if (!silent)
                        System.Windows.MessageBox.Show($"Searchable PDF ready ({pages} page(s), {words} words indexed):\n{outPath}", "Lunaris PDF Offline OCR", MessageBoxButton.OK, MessageBoxImage.Information);
                    return 0;
                }

                case "--to-markdown":
                {
                    if (!File.Exists(primaryInput)) return 2;
                    string dir = Path.GetDirectoryName(primaryInput) ?? Environment.CurrentDirectory;
                    string stem = Path.GetFileNameWithoutExtension(primaryInput);
                    string outMd = Path.Combine(dir, $"{stem}.md");
                    int pages = PdfMarkdownAndBookletService.ExportPdfToMarkdown(primaryInput, outMd);
                    if (!silent)
                        System.Windows.MessageBox.Show($"Exported {pages} page(s) to Markdown:\n{outMd}", "Lunaris PDF to Markdown", MessageBoxButton.OK, MessageBoxImage.Information);
                    return 0;
                }

                case "--export-annotations":
                {
                    if (!File.Exists(primaryInput)) return 2;
                    string dir = Path.GetDirectoryName(primaryInput) ?? Environment.CurrentDirectory;
                    string stem = Path.GetFileNameWithoutExtension(primaryInput);
                    string outMd = Path.Combine(dir, $"{stem}_annotations.md");
                    int count = PdfAnnotationExportService.ExportToMarkdown(primaryInput, outMd);
                    if (!silent)
                        System.Windows.MessageBox.Show($"Exported {count} annotation(s) to:\n{outMd}", "Lunaris PDF Annotations", MessageBoxButton.OK, MessageBoxImage.Information);
                    return 0;
                }

                case "--privacy-scrub":
                {
                    if (!File.Exists(primaryInput)) return 2;
                    string dir = Path.GetDirectoryName(primaryInput) ?? Environment.CurrentDirectory;
                    string stem = Path.GetFileNameWithoutExtension(primaryInput);
                    string outPath = Path.Combine(dir, $"{stem}_sanitized.pdf");
                    PdfPrivacyService.SanitizeMetadata(primaryInput, outPath, clearTitle: false, stripActions: true);
                    if (!silent)
                        System.Windows.MessageBox.Show($"Privacy-scrubbed PDF saved (hidden metadata & scripts removed):\n{outPath}", "Lunaris PDF Privacy Scrub", MessageBoxButton.OK, MessageBoxImage.Information);
                    return 0;
                }

                case "--merge":
                {
                    if (cleanArgs.Count < 4) return 2;
                    string outPath = cleanArgs[1];
                    var inputs = cleanArgs.Skip(2).Where(File.Exists).ToList();
                    if (inputs.Count < 2) return 2;
                    new PdfToolsService().MergePdfs(inputs, outPath);
                    if (!silent)
                        System.Windows.MessageBox.Show($"Merged {inputs.Count} PDFs into:\n{outPath}", "Lunaris PDF Quick Merge", MessageBoxButton.OK, MessageBoxImage.Information);
                    return 0;
                }

                default:
                    return 1;
            }
        }
        catch (Exception ex)
        {
            if (!silent)
                System.Windows.MessageBox.Show($"Lunaris PDF Quick Action failed:\n{ex.Message}", "Lunaris PDF CLI", MessageBoxButton.OK, MessageBoxImage.Error);
            return 3;
        }
    }
}
