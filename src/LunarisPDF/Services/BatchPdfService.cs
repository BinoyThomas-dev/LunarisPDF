using System.IO;

namespace LunarisPDF.Services;

public enum BatchOperationKind
{
    OptimizeLossless,
    OptimizeBalanced150Dpi,
    OptimizeCompact96Dpi,
    WatermarkAll,
    ProtectWithPassword,
    ExportToWord,
    ExportToPng,
    MergeAllIntoOne
}

public sealed record BatchRunSummary(int Succeeded, int Failed, string OutputDirectory, List<string> Errors);

/// <summary>
/// Executes bulk offline PDF workflows safely with per-file magic-byte validation,
/// atomic output writes, cancellation support, and low-hardware memory restraint.
/// </summary>
public sealed class BatchPdfService
{
    private readonly PdfOptimizerService _optimizer = new();
    private readonly PdfToolsService _tools = new();
    private readonly OfficeConversionService _converter = new();
    private readonly PdfRenderService _renderer = new();

    public Task<BatchRunSummary> RunBatchAsync(
        IReadOnlyList<string> inputFiles,
        string outputDirectory,
        BatchOperationKind operation,
        string? watermarkText,
        string? password,
        IProgress<(int Done, int Total, string CurrentFile)>? progress,
        CancellationToken ct)
    {
        return Task.Run(() =>
        {
            Directory.CreateDirectory(outputDirectory);
            int succeeded = 0;
            int failed = 0;
            var errors = new List<string>();
            int total = inputFiles.Count;

            if (operation == BatchOperationKind.MergeAllIntoOne)
            {
                var validFiles = new List<string>();
                for (int i = 0; i < total; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    string f = inputFiles[i];
                    progress?.Report((i + 1, total, Path.GetFileName(f)));
                    var check = SecurityService.ValidatePdfFile(f);
                    if (check.IsValid) validFiles.Add(f);
                    else { failed++; errors.Add($"{Path.GetFileName(f)}: {check.Message}"); }
                }
                if (validFiles.Count >= 2)
                {
                    string mergedOut = Path.Combine(outputDirectory, $"Merged_{DateTime.Now:yyyyMMdd_HHmmss}.pdf");
                    _tools.MergePdfs(validFiles, mergedOut);
                    succeeded = validFiles.Count;
                }
                else
                {
                    errors.Add("At least 2 valid PDF files are required to merge.");
                }
                return new BatchRunSummary(succeeded, failed, outputDirectory, errors);
            }

            for (int i = 0; i < total; i++)
            {
                ct.ThrowIfCancellationRequested();
                string src = inputFiles[i];
                string fileName = Path.GetFileName(src);
                string stem = Path.GetFileNameWithoutExtension(src);
                progress?.Report((i, total, fileName));

                var check = SecurityService.ValidatePdfFile(src);
                if (!check.IsValid)
                {
                    failed++;
                    errors.Add($"{fileName}: {check.Message}");
                    continue;
                }

                try
                {
                    switch (operation)
                    {
                        case BatchOperationKind.OptimizeLossless:
                            _optimizer.Optimize(src, Path.Combine(outputDirectory, $"{stem}_optimized.pdf"), OptimizationPreset.LosslessStructural);
                            break;
                        case BatchOperationKind.OptimizeBalanced150Dpi:
                            _optimizer.Optimize(src, Path.Combine(outputDirectory, $"{stem}_150dpi.pdf"), OptimizationPreset.Balanced150Dpi);
                            break;
                        case BatchOperationKind.OptimizeCompact96Dpi:
                            _optimizer.Optimize(src, Path.Combine(outputDirectory, $"{stem}_compact.pdf"), OptimizationPreset.Screen96Dpi);
                            break;
                        case BatchOperationKind.WatermarkAll:
                            _tools.AddWatermarkAndPageNumbers(src, string.IsNullOrWhiteSpace(watermarkText) ? "CONFIDENTIAL" : watermarkText.Trim(), false, Path.Combine(outputDirectory, $"{stem}_watermarked.pdf"));
                            break;
                        case BatchOperationKind.ProtectWithPassword:
                            string pwd = string.IsNullOrEmpty(password) ? "lunaris" : password;
                            _tools.ProtectPdf(src, pwd, pwd + "_owner", allowPrint: true, allowCopy: false, Path.Combine(outputDirectory, $"{stem}_protected.pdf"));
                            break;
                        case BatchOperationKind.ExportToWord:
                            _converter.ConvertPdfToWord(src, Path.Combine(outputDirectory, $"{stem}.docx"), preserveVisualLayoutAsImages: false);
                            break;
                        case BatchOperationKind.ExportToPng:
                            string imgSub = Path.Combine(outputDirectory, $"{stem}_pages");
                            Directory.CreateDirectory(imgSub);
                            _renderer.ExportAllPagesToPng(src, imgSub);
                            break;
                    }
                    succeeded++;
                }
                catch (Exception ex)
                {
                    failed++;
                    errors.Add($"{fileName}: {ex.Message}");
                }
                progress?.Report((i + 1, total, fileName));
            }

            return new BatchRunSummary(succeeded, failed, outputDirectory, errors);
        }, ct);
    }
}
