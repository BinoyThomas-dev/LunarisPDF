using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using PdfSharpCore;
using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using Windows.Devices.Enumeration;
using Windows.Devices.Scanners;
using Windows.Storage;

namespace LunarisPDF.Services;

public sealed class ScannerDeviceInfo
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public override string ToString() => Name;
}

public sealed class ScanCaptureOptions
{
    public string SourceMode { get; init; } = "Auto"; // Auto, Flatbed, Feeder
    public int Dpi { get; init; } = 200;
    public string ColorMode { get; init; } = "Color"; // Color, Grayscale, Monochrome
}

public sealed class ScannedPageItem
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
    public string RawImagePath { get; set; } = "";
    public string ProcessedImagePath { get; set; } = "";
    public double DetectedSkewDegrees { get; set; }
    public int ManualRotationDegrees { get; set; }
    public string Label { get; set; } = "";
}

public sealed class PdfScannerService
{
    public async Task<List<ScannerDeviceInfo>> DiscoverScannersAsync()
    {
        var list = new List<ScannerDeviceInfo>();
        try
        {
            var devices = await DeviceInformation.FindAllAsync(DeviceClass.ImageScanner);
            foreach (var d in devices)
            {
                list.Add(new ScannerDeviceInfo
                {
                    Id = d.Id,
                    Name = string.IsNullOrWhiteSpace(d.Name) ? "Windows Image Scanner" : d.Name
                });
            }
        }
        catch
        {
            // WIA / WinRT scanner service unavailable
        }
        return list;
    }

    public async Task<List<string>> ScanPagesToTempFolderAsync(
        string deviceId,
        ScanCaptureOptions options,
        string outputFolder,
        CancellationToken ct = default)
    {
        Directory.CreateDirectory(outputFolder);

        var scanner = await ImageScanner.FromIdAsync(deviceId);
        if (scanner == null)
            throw new InvalidOperationException("Could not connect to the selected scanner.");

        ImageScannerScanSource source = options.SourceMode switch
        {
            "Flatbed" when scanner.IsScanSourceSupported(ImageScannerScanSource.Flatbed) => ImageScannerScanSource.Flatbed,
            "Feeder" when scanner.IsScanSourceSupported(ImageScannerScanSource.Feeder) => ImageScannerScanSource.Feeder,
            _ => scanner.IsScanSourceSupported(ImageScannerScanSource.AutoConfigured)
                ? ImageScannerScanSource.AutoConfigured
                : (scanner.IsScanSourceSupported(ImageScannerScanSource.Flatbed)
                    ? ImageScannerScanSource.Flatbed
                    : ImageScannerScanSource.Feeder)
        };

        ConfigureScannerSource(scanner, source, options);

        var folder = await StorageFolder.GetFolderFromPathAsync(outputFolder);
        var scanOp = scanner.ScanFilesToFolderAsync(source, folder);
        using var reg = ct.Register(() => scanOp.Cancel());
        var result = await scanOp;

        var paths = new List<string>();
        foreach (var file in result.ScannedFiles)
        {
            if (!string.IsNullOrWhiteSpace(file.Path) && File.Exists(file.Path))
                paths.Add(file.Path);
        }
        return paths;
    }

    private static void ConfigureScannerSource(ImageScanner scanner, ImageScannerScanSource source, ScanCaptureOptions options)
    {
        try
        {
            var colorMode = options.ColorMode switch
            {
                "Grayscale" => ImageScannerColorMode.Grayscale,
                "Monochrome" => ImageScannerColorMode.Monochrome,
                _ => ImageScannerColorMode.Color
            };

            if (source == ImageScannerScanSource.Flatbed && scanner.FlatbedConfiguration != null)
            {
                var cfg = scanner.FlatbedConfiguration;
                if (cfg.IsFormatSupported(ImageScannerFormat.Png)) cfg.Format = ImageScannerFormat.Png;
                if (cfg.IsColorModeSupported(colorMode)) cfg.ColorMode = colorMode;
                float dpi = Math.Clamp(options.Dpi, (int)cfg.MinResolution.DpiX, (int)cfg.MaxResolution.DpiX);
                cfg.DesiredResolution = new ImageScannerResolution { DpiX = dpi, DpiY = dpi };
            }
            else if (source == ImageScannerScanSource.Feeder && scanner.FeederConfiguration != null)
            {
                var cfg = scanner.FeederConfiguration;
                if (cfg.IsFormatSupported(ImageScannerFormat.Png)) cfg.Format = ImageScannerFormat.Png;
                if (cfg.IsColorModeSupported(colorMode)) cfg.ColorMode = colorMode;
                float dpi = Math.Clamp(options.Dpi, (int)cfg.MinResolution.DpiX, (int)cfg.MaxResolution.DpiX);
                cfg.DesiredResolution = new ImageScannerResolution { DpiX = dpi, DpiY = dpi };
            }
            else if (source == ImageScannerScanSource.AutoConfigured && scanner.AutoConfiguration != null)
            {
                if (scanner.AutoConfiguration.IsFormatSupported(ImageScannerFormat.Png))
                    scanner.AutoConfiguration.Format = ImageScannerFormat.Png;
            }
        }
        catch
        {
            // Fall back to scanner defaults if a driver rejects a capability property
        }
    }

    public double ProcessScanImage(
        string inputImagePath,
        string outputPngPath,
        bool autoDeskew,
        bool enhanceContrast,
        int extraRotationDegrees = 0)
    {
        using var srcOrig = new Bitmap(inputImagePath);
        using var src = new Bitmap(srcOrig.Width, srcOrig.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(src))
        {
            g.Clear(System.Drawing.Color.White);
            g.DrawImage(srcOrig, 0, 0, srcOrig.Width, srcOrig.Height);
        }

        double skewAngle = autoDeskew ? DetectSkewAngleDegrees(src) : 0.0;
        double totalAngle = extraRotationDegrees + (Math.Abs(skewAngle) >= 0.35 ? -skewAngle : 0.0);

        Bitmap working = Math.Abs(totalAngle) >= 0.35
            ? RotateBitmapWhiteFill(src, totalAngle)
            : new Bitmap(src);

        try
        {
            if (enhanceContrast)
                EnhanceScanContrastInPlace(working);

            working.Save(outputPngPath, ImageFormat.Png);
        }
        finally
        {
            working.Dispose();
        }

        return Math.Abs(skewAngle) >= 0.35 ? skewAngle : 0.0;
    }

    private static double DetectSkewAngleDegrees(Bitmap bmp)
    {
        // Downsample to ~360px width for fast horizontal-projection variance sweep
        int targetW = Math.Min(360, bmp.Width);
        int targetH = Math.Max(40, (int)Math.Round(bmp.Height * (targetW / (double)bmp.Width)));

        using var small = new Bitmap(targetW, targetH, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(small))
        {
            g.InterpolationMode = InterpolationMode.Bilinear;
            g.DrawImage(bmp, 0, 0, targetW, targetH);
        }

        byte[] darkMap = ExtractBinaryDarkMap(small, targetW, targetH);

        double bestAngle = 0.0;
        double bestScore = EvaluateProjectionVariance(darkMap, targetW, targetH, 0.0);

        // Coarse sweep: -10 to +10 degrees in 1.0 deg steps
        for (double a = -10.0; a <= 10.0; a += 1.0)
        {
            double score = EvaluateProjectionVariance(darkMap, targetW, targetH, a);
            if (score > bestScore)
            {
                bestScore = score;
                bestAngle = a;
            }
        }

        // Fine sweep: +-1.0 degrees in 0.25 deg steps
        double center = bestAngle;
        for (double a = center - 1.0; a <= center + 1.0; a += 0.25)
        {
            double score = EvaluateProjectionVariance(darkMap, targetW, targetH, a);
            if (score > bestScore)
            {
                bestScore = score;
                bestAngle = a;
            }
        }

        return bestAngle;
    }

    private static byte[] ExtractBinaryDarkMap(Bitmap small, int w, int h)
    {
        var rect = new Rectangle(0, 0, w, h);
        var data = small.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int stride = data.Stride;
        byte[] raw = new byte[stride * h];
        Marshal.Copy(data.Scan0, raw, 0, raw.Length);
        small.UnlockBits(data);

        byte[] map = new byte[w * h];
        for (int y = 0; y < h; y++)
        {
            int rowOff = y * stride;
            for (int x = 0; x < w; x++)
            {
                int idx = rowOff + x * 4;
                int lum = (raw[idx + 2] * 77 + raw[idx + 1] * 150 + raw[idx] * 29) >> 8;
                map[y * w + x] = lum < 175 ? (byte)1 : (byte)0;
            }
        }
        return map;
    }

    private static double EvaluateProjectionVariance(byte[] darkMap, int w, int h, double angleDeg)
    {
        double rad = angleDeg * Math.PI / 180.0;
        double sinA = Math.Sin(rad);
        double cosA = Math.Cos(rad);
        double cx = w * 0.5;
        double cy = h * 0.5;

        int[] hist = new int[h];
        // Skip outer 6% margin to avoid scanner edge borders
        int xStart = (int)(w * 0.06);
        int xEnd = (int)(w * 0.94);
        int yStart = (int)(h * 0.06);
        int yEnd = (int)(h * 0.94);

        for (int y = yStart; y < yEnd; y++)
        {
            int rowBase = y * w;
            double dy = y - cy;
            for (int x = xStart; x < xEnd; x++)
            {
                if (darkMap[rowBase + x] == 0) continue;
                int ry = (int)Math.Round(-(x - cx) * sinA + dy * cosA + cy);
                if ((uint)ry < (uint)h) hist[ry]++;
            }
        }

        double sum = 0;
        double sumSq = 0;
        for (int i = 0; i < h; i++)
        {
            double v = hist[i];
            sum += v;
            sumSq += v * v;
        }
        double mean = sum / h;
        return (sumSq / h) - (mean * mean);
    }

    private static Bitmap RotateBitmapWhiteFill(Bitmap src, double angleDeg)
    {
        int w = src.Width;
        int h = src.Height;
        double absRot = Math.Abs(angleDeg % 180.0);
        bool swapDims = Math.Abs(absRot - 90.0) < 15.0;
        int outW = swapDims ? h : w;
        int outH = swapDims ? w : h;

        var dst = new Bitmap(outW, outH, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(dst);
        g.Clear(System.Drawing.Color.White);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.SmoothingMode = SmoothingMode.HighQuality;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        g.TranslateTransform(outW / 2f, outH / 2f);
        g.RotateTransform((float)angleDeg);
        g.TranslateTransform(-w / 2f, -h / 2f);
        g.DrawImage(src, 0, 0, w, h);
        return dst;
    }

    private static void EnhanceScanContrastInPlace(Bitmap bmp)
    {
        int w = bmp.Width;
        int h = bmp.Height;
        var rect = new Rectangle(0, 0, w, h);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        int stride = data.Stride;
        byte[] px = new byte[stride * h];
        Marshal.Copy(data.Scan0, px, 0, px.Length);

        // Build luminance histogram to find adaptive white point (paper background) & black point
        int[] hist = new int[256];
        int total = w * h;
        for (int y = 0; y < h; y++)
        {
            int ro = y * stride;
            for (int x = 0; x < w; x++)
            {
                int i = ro + x * 4;
                int lum = (px[i + 2] * 77 + px[i + 1] * 150 + px[i] * 29) >> 8;
                hist[lum]++;
            }
        }

        int blackPt = 18;
        int whitePt = 235;
        int acc = 0;
        for (int i = 0; i < 256; i++)
        {
            acc += hist[i];
            if (acc >= total * 0.015) { blackPt = Math.Min(i, 60); break; }
        }
        acc = 0;
        for (int i = 255; i >= 0; i--)
        {
            acc += hist[i];
            if (acc >= total * 0.12) { whitePt = Math.Max(i, 195); break; }
        }

        double span = Math.Max(20, whitePt - blackPt);
        byte[] lut = new byte[256];
        for (int i = 0; i < 256; i++)
        {
            double v = (i - blackPt) / span;
            v = Math.Clamp(v, 0.0, 1.0);
            // Slight S-curve whitening for bright paper backgrounds
            if (v > 0.88) v = 1.0;
            lut[i] = (byte)Math.Round(v * 255.0);
        }

        for (int y = 0; y < h; y++)
        {
            int ro = y * stride;
            for (int x = 0; x < w; x++)
            {
                int i = ro + x * 4;
                px[i] = lut[px[i]];
                px[i + 1] = lut[px[i + 1]];
                px[i + 2] = lut[px[i + 2]];
            }
        }

        Marshal.Copy(px, 0, data.Scan0, px.Length);
        bmp.UnlockBits(data);
    }

    public void BuildPdfFromImages(IReadOnlyList<string> imagePaths, string outputPdfPath, string pageSizeMode = "AutoFit")
    {
        if (imagePaths.Count == 0)
            throw new InvalidOperationException("Add or scan at least one page before creating a PDF.");

        using var doc = new PdfDocument();
        doc.Info.Creator = "Lunaris PDF v2.0.0";

        foreach (var imgPath in imagePaths)
        {
            if (!File.Exists(imgPath)) continue;
            using var ximg = XImage.FromFile(imgPath);

            var page = doc.AddPage();
            if (pageSizeMode == "A4")
            {
                page.Size = PageSize.A4;
                if (ximg.PixelWidth > ximg.PixelHeight) page.Orientation = PageOrientation.Landscape;
            }
            else if (pageSizeMode == "Letter")
            {
                page.Size = PageSize.Letter;
                if (ximg.PixelWidth > ximg.PixelHeight) page.Orientation = PageOrientation.Landscape;
            }
            else
            {
                double ptW = ximg.PixelWidth * 72.0 / Math.Max(72.0, ximg.HorizontalResolution);
                double ptH = ximg.PixelHeight * 72.0 / Math.Max(72.0, ximg.VerticalResolution);
                page.Width = XUnit.FromPoint(ptW);
                page.Height = XUnit.FromPoint(ptH);
            }

            using var gfx = XGraphics.FromPdfPage(page);
            double pw = page.Width.Point;
            double ph = page.Height.Point;
            double scale = Math.Min(pw / ximg.PixelWidth, ph / ximg.PixelHeight);
            double dw = ximg.PixelWidth * scale;
            double dh = ximg.PixelHeight * scale;
            double dx = (pw - dw) / 2.0;
            double dy = (ph - dh) / 2.0;
            gfx.DrawImage(ximg, dx, dy, dw, dh);
        }

        doc.Save(outputPdfPath);
    }
}
