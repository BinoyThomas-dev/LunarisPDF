using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using LunarisPDF.Services;

namespace LunarisPDF.Dialogs;

public partial class ScannerImportDialog : Window
{
    private readonly PdfScannerService _scannerService = new();
    private readonly List<ScannedPageItem> _pages = new();
    private readonly string _sessionTempDir;

    public string? CreatedPdfPath { get; private set; }
    public bool RequestOcrAfterOpen { get; private set; }

    public ScannerImportDialog()
    {
        InitializeComponent();
        _sessionTempDir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"lunaris_scan_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_sessionTempDir);
        Loaded += async (_, _) => await RefreshScannersAsync();
    }

    private async Task RefreshScannersAsync()
    {
        StatusText.Text = "Searching for Windows WIA scanners...";
        var devices = await _scannerService.DiscoverScannersAsync();
        ScannerCombo.ItemsSource = devices;
        if (devices.Count > 0)
        {
            ScannerCombo.SelectedIndex = 0;
            ScanNowBtn.IsEnabled = true;
            StatusText.Text = $"{devices.Count} scanner(s) ready. Click Scan Now or import scan images.";
        }
        else
        {
            ScanNowBtn.IsEnabled = false;
            StatusText.Text = "No physical scanner detected. You can still use 'Import Scan Images...' to deskew and assemble scans.";
        }
    }

    private async void RefreshScanners_Click(object sender, RoutedEventArgs e)
    {
        await RefreshScannersAsync();
    }

    private async void ScanNow_Click(object sender, RoutedEventArgs e)
    {
        if (ScannerCombo.SelectedItem is not ScannerDeviceInfo dev)
        {
            System.Windows.MessageBox.Show(this, "No scanner selected.", "Scanner Import", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            ScanNowBtn.IsEnabled = false;
            StatusText.Text = $"Scanning from {dev.Name}...";

            var opts = new ScanCaptureOptions
            {
                SourceMode = (SourceCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Auto",
                Dpi = int.TryParse((DpiCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString(), out int dpi) ? dpi : 200,
                ColorMode = (ColorModeCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Color"
            };

            string batchDir = System.IO.Path.Combine(_sessionTempDir, $"batch_{DateTime.Now:HHmmssfff}");
            var rawFiles = await _scannerService.ScanPagesToTempFolderAsync(dev.Id, opts, batchDir);
            if (rawFiles.Count == 0)
            {
                StatusText.Text = "Scanner returned no pages.";
                return;
            }

            await ProcessAndAddFilesAsync(rawFiles);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(this,
                $"Scanning failed:\n{ex.Message}",
                "Scanner Error", MessageBoxButton.OK, MessageBoxImage.Error);
            StatusText.Text = "Scan failed.";
        }
        finally
        {
            ScanNowBtn.IsEnabled = ScannerCombo.SelectedItem != null;
        }
    }

    private async void ImportImages_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Import Scanned Pages or Document Photos",
            Multiselect = true,
            Filter = "Image Files (*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff)|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff"
        };
        if (dlg.ShowDialog(this) != true || dlg.FileNames.Length == 0) return;

        await ProcessAndAddFilesAsync(dlg.FileNames);
    }

    private async Task ProcessAndAddFilesAsync(IEnumerable<string> rawFiles)
    {
        bool deskew = AutoDeskewCheck.IsChecked == true;
        bool contrast = EnhanceContrastCheck.IsChecked == true;

        var list = rawFiles.ToList();
        StatusText.Text = $"Processing {list.Count} page(s) (deskew & cleanup)...";

        foreach (var rawPath in list)
        {
            string outPng = System.IO.Path.Combine(_sessionTempDir, $"clean_{Guid.NewGuid():N}.png");
            double skew = await Task.Run(() =>
                _scannerService.ProcessScanImage(rawPath, outPng, deskew, contrast, 0));

            int idx = _pages.Count + 1;
            string skewNote = Math.Abs(skew) >= 0.35 ? $" (deskewed {skew:+0.0;-0.0} deg)" : " (straight)";
            _pages.Add(new ScannedPageItem
            {
                RawImagePath = rawPath,
                ProcessedImagePath = outPng,
                DetectedSkewDegrees = skew,
                ManualRotationDegrees = 0,
                Label = $"Page {idx}{skewNote}"
            });
        }

        RefreshPagesList(_pages.Count - 1);
        StatusText.Text = $"{_pages.Count} page(s) ready for PDF assembly.";
    }

    private void RefreshPagesList(int selectIndex = -1)
    {
        for (int i = 0; i < _pages.Count; i++)
        {
            var p = _pages[i];
            string skewNote = Math.Abs(p.DetectedSkewDegrees) >= 0.35 ? $" (deskewed {p.DetectedSkewDegrees:+0.0;-0.0} deg)" : "";
            string rotNote = p.ManualRotationDegrees != 0 ? $" [+{p.ManualRotationDegrees} deg]" : "";
            p.Label = $"Page {i + 1}{skewNote}{rotNote}";
        }
        PagesList.ItemsSource = null;
        PagesList.ItemsSource = _pages;
        if (_pages.Count > 0)
        {
            PagesList.SelectedIndex = Math.Clamp(selectIndex >= 0 ? selectIndex : 0, 0, _pages.Count - 1);
        }
        else
        {
            SelectedPagePreview.Source = null;
        }
    }

    private void PagesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PagesList.SelectedItem is not ScannedPageItem item || !File.Exists(item.ProcessedImagePath))
        {
            SelectedPagePreview.Source = null;
            return;
        }

        try
        {
            var bi = new BitmapImage();
            bi.BeginInit();
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.UriSource = new Uri(item.ProcessedImagePath, UriKind.Absolute);
            bi.EndInit();
            bi.Freeze();
            SelectedPagePreview.Source = bi;
        }
        catch
        {
            SelectedPagePreview.Source = null;
        }
    }

    private void MoveUp_Click(object sender, RoutedEventArgs e)
    {
        int i = PagesList.SelectedIndex;
        if (i <= 0) return;
        (_pages[i - 1], _pages[i]) = (_pages[i], _pages[i - 1]);
        RefreshPagesList(i - 1);
    }

    private void MoveDown_Click(object sender, RoutedEventArgs e)
    {
        int i = PagesList.SelectedIndex;
        if (i < 0 || i >= _pages.Count - 1) return;
        (_pages[i + 1], _pages[i]) = (_pages[i], _pages[i + 1]);
        RefreshPagesList(i + 1);
    }

    private async void RotatePage_Click(object sender, RoutedEventArgs e)
    {
        int i = PagesList.SelectedIndex;
        if (i < 0 || i >= _pages.Count) return;

        var item = _pages[i];
        item.ManualRotationDegrees = (item.ManualRotationDegrees + 90) % 360;
        bool deskew = AutoDeskewCheck.IsChecked == true;
        bool contrast = EnhanceContrastCheck.IsChecked == true;
        string newPng = System.IO.Path.Combine(_sessionTempDir, $"rot_{Guid.NewGuid():N}.png");

        StatusText.Text = $"Rotating page {i + 1}...";
        await Task.Run(() =>
            _scannerService.ProcessScanImage(item.RawImagePath, newPng, deskew, contrast, item.ManualRotationDegrees));
        item.ProcessedImagePath = newPng;
        RefreshPagesList(i);
        StatusText.Text = $"Page {i + 1} rotated.";
    }

    private void RemovePage_Click(object sender, RoutedEventArgs e)
    {
        int i = PagesList.SelectedIndex;
        if (i < 0 || i >= _pages.Count) return;
        _pages.RemoveAt(i);
        RefreshPagesList(Math.Min(i, _pages.Count - 1));
    }

    private void CreatePdf_Click(object sender, RoutedEventArgs e)
    {
        if (_pages.Count == 0)
        {
            System.Windows.MessageBox.Show(this,
                "Scan or import at least one page before creating a PDF.",
                "No Pages", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var saveDlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Save Scanned PDF",
            FileName = $"Scanned_Document_{DateTime.Now:yyyyMMdd_HHmm}.pdf",
            Filter = "PDF Document (*.pdf)|*.pdf"
        };
        if (saveDlg.ShowDialog(this) != true) return;

        try
        {
            string pageSize = (PageSizeCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "AutoFit";
            _scannerService.BuildPdfFromImages(
                _pages.Select(p => p.ProcessedImagePath).ToList(),
                saveDlg.FileName,
                pageSize);

            CreatedPdfPath = saveDlg.FileName;
            RequestOcrAfterOpen = RunOcrAfterCheck.IsChecked == true;
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(this,
                $"Could not build PDF from scanned pages:\n{ex.Message}",
                "PDF Creation Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
