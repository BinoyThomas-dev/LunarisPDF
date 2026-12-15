using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using LunarisPDF.Helpers;
using LunarisPDF.Services;

namespace LunarisPDF.Dialogs;

public partial class BatchProcessDialog : Window
{
    private const int MaxBatchFiles = 100;
    private readonly ObservableCollection<string> _files = new();
    private readonly BatchPdfService _service = new();
    private CancellationTokenSource? _cts;

    public BatchProcessDialog()
    {
        InitializeComponent();
        FilesListBox.ItemsSource = _files;
        OutputDirBox.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "LunarisPDF-Batch");
        SourceInitialized += (_, _) => WindowsThemeHelper.ApplyWindowTheme(this, App.CurrentTheme == Models.AppThemeMode.Dark);
    }

    private void AddFiles_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Filter = "PDF Documents (*.pdf)|*.pdf", Multiselect = true };
        if (dlg.ShowDialog() != true) return;
        foreach (var f in dlg.FileNames)
        {
            if (_files.Count >= MaxBatchFiles) break;
            if (!_files.Contains(f, StringComparer.OrdinalIgnoreCase)) _files.Add(f);
        }
        UpdateCount();
    }

    private void AddFolder_Click(object sender, RoutedEventArgs e)
    {
        using var dlg = new System.Windows.Forms.FolderBrowserDialog { Description = "Select folder containing PDF files" };
        if (dlg.ShowDialog() != System.Windows.Forms.DialogResult.OK) return;
        foreach (var f in Directory.GetFiles(dlg.SelectedPath, "*.pdf", SearchOption.TopDirectoryOnly))
        {
            if (_files.Count >= MaxBatchFiles) break;
            if (!_files.Contains(f, StringComparer.OrdinalIgnoreCase)) _files.Add(f);
        }
        UpdateCount();
    }

    private void ClearFiles_Click(object sender, RoutedEventArgs e)
    {
        _files.Clear();
        UpdateCount();
    }

    private void UpdateCount() => FileCountLabel.Text = $"{_files.Count} file(s) queued (max {MaxBatchFiles})";

    private void OperationCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ParamBox == null || ParamLabel == null) return;
        string tag = (OperationCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? string.Empty;
        if (tag == "WatermarkAll")
        {
            ParamLabel.Text = "Watermark Text";
            ParamBox.IsEnabled = true;
            if (string.IsNullOrWhiteSpace(ParamBox.Text)) ParamBox.Text = "CONFIDENTIAL";
        }
        else if (tag == "ProtectWithPassword")
        {
            ParamLabel.Text = "Open Password (for all files)";
            ParamBox.IsEnabled = true;
            ParamBox.Text = string.Empty;
        }
        else
        {
            ParamLabel.Text = "No extra parameter needed";
            ParamBox.IsEnabled = false;
            ParamBox.Text = string.Empty;
        }
    }

    private void BrowseOutput_Click(object sender, RoutedEventArgs e)
    {
        using var dlg = new System.Windows.Forms.FolderBrowserDialog { Description = "Choose output folder for batch results" };
        if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            OutputDirBox.Text = dlg.SelectedPath;
    }

    private async void RunBatch_Click(object sender, RoutedEventArgs e)
    {
        if (_files.Count == 0)
        {
            System.Windows.MessageBox.Show("Please add at least one PDF file.", "Batch Processing Studio", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        string outDir = OutputDirBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(outDir))
        {
            System.Windows.MessageBox.Show("Please select an output folder.", "Batch Processing Studio", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        string tag = (OperationCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "OptimizeLossless";
        var op = Enum.TryParse<BatchOperationKind>(tag, out var parsed) ? parsed : BatchOperationKind.OptimizeLossless;

        if (op == BatchOperationKind.ProtectWithPassword && string.IsNullOrWhiteSpace(ParamBox.Text))
        {
            System.Windows.MessageBox.Show("Please enter a password to encrypt the selected PDFs.", "Batch Processing Studio", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        RunBatchBtn.IsEnabled = false;
        _cts = new CancellationTokenSource();
        var progress = new Progress<(int Done, int Total, string CurrentFile)>(p =>
        {
            BatchProgress.Maximum = Math.Max(1, p.Total);
            BatchProgress.Value = p.Done;
            ProgressLabel.Text = $"Processing {p.Done}/{p.Total}: {p.CurrentFile}";
        });

        try
        {
            var summary = await _service.RunBatchAsync(
                _files.ToList(), outDir, op,
                op == BatchOperationKind.WatermarkAll ? ParamBox.Text : null,
                op == BatchOperationKind.ProtectWithPassword ? ParamBox.Text : null,
                progress, _cts.Token);

            ProgressLabel.Text = $"Done: {summary.Succeeded} succeeded, {summary.Failed} failed.";
            string detail = summary.Errors.Count > 0 ? "\n\nNotes:\n" + string.Join("\n", summary.Errors.Take(6)) : "";
            var res = System.Windows.MessageBox.Show(
                $"Batch complete!\n\u2022 Succeeded: {summary.Succeeded}\n\u2022 Failed: {summary.Failed}\n\u2022 Output: {summary.OutputDirectory}{detail}\n\nOpen output folder now?",
                "Batch Processing Complete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Information);
            if (res == MessageBoxResult.Yes)
                Process.Start(new ProcessStartInfo("explorer.exe", summary.OutputDirectory) { UseShellExecute = true });
        }
        catch (OperationCanceledException)
        {
            ProgressLabel.Text = "Batch job cancelled.";
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Batch failed:\n{ex.Message}", "Batch Processing Studio", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            RunBatchBtn.IsEnabled = true;
            _cts?.Dispose();
            _cts = null;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        if (_cts != null) _cts.Cancel();
        else Close();
    }
}
