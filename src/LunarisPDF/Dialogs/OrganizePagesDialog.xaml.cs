using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using LunarisPDF.Helpers;
using LunarisPDF.Models;
using LunarisPDF.Services;

namespace LunarisPDF.Dialogs;

public sealed class OrganizePageRow : INotifyPropertyChanged
{
    private string _displayLabel = string.Empty;
    private string _badge = string.Empty;
    private BitmapSource? _thumbnail;
    private int _rotationAngle;

    public PageRestructureItem Item { get; }

    public string DisplayLabel
    {
        get => _displayLabel;
        set { _displayLabel = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(DisplayLabel))); }
    }

    public string Badge
    {
        get => _badge;
        set { _badge = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Badge))); }
    }

    public BitmapSource? Thumbnail
    {
        get => _thumbnail;
        set { _thumbnail = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Thumbnail))); }
    }

    public int RotationAngle
    {
        get => _rotationAngle;
        set { _rotationAngle = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(RotationAngle))); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public OrganizePageRow(PageRestructureItem item, int positionOneBased, BitmapSource? existingThumb = null)
    {
        Item = item;
        _thumbnail = existingThumb;
        UpdateMeta(positionOneBased);
    }

    public void UpdateMeta(int positionOneBased)
    {
        DisplayLabel = $"#{positionOneBased} \u2022 {Item.DisplayLabel}";
        RotationAngle = Item.RotationDelta;
        Badge = Item.RotationDelta == 0 ? "" : $"{Item.RotationDelta}\u00B0";
    }
}

public partial class OrganizePagesDialog : Window
{
    private readonly ObservableCollection<OrganizePageRow> _rows = new();
    private readonly string _sourcePath;
    private readonly PdfRenderService _renderer;
    private readonly PdfToolsService _tools = new();
    private readonly CancellationTokenSource _thumbCts = new();
    private System.Windows.Point _dragStartPoint;
    private bool _isDragging;

    public List<PageRestructureItem> ResultPlan => _rows.Select(r => r.Item).ToList();
    public bool ApplyInPlace { get; private set; }
    public bool OptimizeOutput => OptimizeAfterCheck.IsChecked == true;
    public string NewTitle => MetaTitleBox.Text.Trim();
    public string NewAuthor => MetaAuthorBox.Text.Trim();
    public string NewSubject => MetaSubjectBox.Text.Trim();

    public OrganizePagesDialog(string sourcePdfPath, int pageCount, PdfMetadataInfo metadata, PdfRenderService renderer)
    {
        InitializeComponent();
        _sourcePath = sourcePdfPath;
        _renderer = renderer;
        PageList.ItemsSource = _rows;

        DocSummaryText.Text = $"{Path.GetFileName(sourcePdfPath)}  \u2022  {pageCount} pages  \u2022  Drag thumbnails to reorder, Ctrl+Drag out to Explorer, or multi-select for bulk actions.";
        MetaTitleBox.Text = metadata.Title == "(Not set)" ? "" : metadata.Title;
        MetaAuthorBox.Text = metadata.Author == "(Not set)" ? "" : metadata.Author;
        MetaSubjectBox.Text = metadata.Subject == "(Not set)" ? "" : metadata.Subject;

        for (int i = 0; i < pageCount; i++)
        {
            var item = new PageRestructureItem
            {
                SourceFilePath = sourcePdfPath,
                SourcePageIndexZeroBased = i,
                DisplayLabel = $"Page {i + 1}"
            };
            _rows.Add(new OrganizePageRow(item, i + 1));
        }

        if (_rows.Count > 0) PageList.SelectedIndex = 0;
        SourceInitialized += (_, _) => WindowsThemeHelper.ApplyWindowTheme(this, App.IsDarkTheme);
        Closed += (_, _) => _thumbCts.Cancel();

        _ = LoadThumbnailsAsync(_rows.ToList(), _thumbCts.Token);
    }

    private async Task LoadThumbnailsAsync(List<OrganizePageRow> targetRows, CancellationToken ct)
    {
        foreach (var row in targetRows)
        {
            if (ct.IsCancellationRequested) break;
            if (row.Thumbnail != null || row.Item.IsBlankPage || string.IsNullOrWhiteSpace(row.Item.SourceFilePath))
                continue;
            try
            {
                var bmp = await Task.Run(() => _renderer.RenderThumbnail(row.Item.SourceFilePath, row.Item.SourcePageIndexZeroBased), ct);
                if (!ct.IsCancellationRequested)
                    Dispatcher.Invoke(() => row.Thumbnail = bmp);
            }
            catch
            {
                // Ignore individual thumbnail failures
            }
        }
    }

    private void RefreshIndices(int? selectIndex = null)
    {
        for (int i = 0; i < _rows.Count; i++)
            _rows[i].UpdateMeta(i + 1);

        if (selectIndex.HasValue && _rows.Count > 0)
        {
            PageList.SelectedItems.Clear();
            PageList.SelectedIndex = Math.Clamp(selectIndex.Value, 0, _rows.Count - 1);
        }
        UpdateSelectionStatus();
    }

    private void UpdateSelectionStatus()
    {
        int sel = PageList.SelectedItems.Count;
        SelectionStatusText.Text = sel == 0 ? $"{_rows.Count} pages" : $"{sel} selected / {_rows.Count} total";
    }

    private void PageList_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateSelectionStatus();

    private void PageList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(null);
    }

    private void PageList_PreviewMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || _isDragging) return;
        var pos = e.GetPosition(null);
        var diff = _dragStartPoint - pos;
        if (Math.Abs(diff.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(diff.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;

        var listBoxItem = FindAncestor<ListBoxItem>((DependencyObject)e.OriginalSource);
        if (listBoxItem?.DataContext is not OrganizePageRow draggedRow) return;

        _isDragging = true;
        try
        {
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            {
                // Ctrl+Drag out to Windows Explorer / Desktop as a real extracted PDF file
                var selectedRows = GetSelectedRowsInOrder();
                if (selectedRows.Count == 0) selectedRows.Add(draggedRow);

                string stem = Path.GetFileNameWithoutExtension(_sourcePath);
                string tempDir = Path.Combine(Path.GetTempPath(), "LunarisPDF_DragOut");
                Directory.CreateDirectory(tempDir);
                string outFile = Path.Combine(tempDir, $"{stem}_extracted_{selectedRows.Count}p_{DateTime.Now:HHmmss}.pdf");
                _tools.RestructurePdf(selectedRows.Select(r => r.Item), outFile);

                var fileDrop = new System.Windows.DataObject(System.Windows.DataFormats.FileDrop, new[] { outFile });
                DragDrop.DoDragDrop(PageList, fileDrop, System.Windows.DragDropEffects.Copy);
            }
            else
            {
                var data = new System.Windows.DataObject("LunarisPageRow", draggedRow);
                DragDrop.DoDragDrop(listBoxItem, data, System.Windows.DragDropEffects.Move);
            }
        }
        finally
        {
            _isDragging = false;
        }
    }

    private void PageList_DragOver(object sender, System.Windows.DragEventArgs e)
    {
        if (e.Data.GetDataPresent("LunarisPageRow"))
            e.Effects = System.Windows.DragDropEffects.Move;
        else
            e.Effects = System.Windows.DragDropEffects.None;
        e.Handled = true;
    }

    private void PageList_Drop(object sender, System.Windows.DragEventArgs e)
    {
        if (!e.Data.GetDataPresent("LunarisPageRow")) return;
        if (e.Data.GetData("LunarisPageRow") is not OrganizePageRow sourceRow) return;

        var targetContainer = FindAncestor<ListBoxItem>((DependencyObject)e.OriginalSource);
        int oldIdx = _rows.IndexOf(sourceRow);
        if (oldIdx < 0) return;

        int newIdx = targetContainer?.DataContext is OrganizePageRow targetRow
            ? _rows.IndexOf(targetRow)
            : _rows.Count - 1;
        if (newIdx < 0 || oldIdx == newIdx) return;

        _rows.Move(oldIdx, newIdx);
        RefreshIndices(newIdx);
    }

    private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current != null)
        {
            if (current is T match) return match;
            current = VisualTreeHelper.GetParent(current);
        }
        return null;
    }

    private List<OrganizePageRow> GetSelectedRowsInOrder()
    {
        var selected = PageList.SelectedItems.OfType<OrganizePageRow>().ToHashSet();
        return _rows.Where(r => selected.Contains(r)).ToList();
    }

    private void MoveUp_Click(object sender, RoutedEventArgs e)
    {
        int idx = PageList.SelectedIndex;
        if (idx <= 0) return;
        _rows.Move(idx, idx - 1);
        RefreshIndices(idx - 1);
    }

    private void MoveDown_Click(object sender, RoutedEventArgs e)
    {
        int idx = PageList.SelectedIndex;
        if (idx < 0 || idx >= _rows.Count - 1) return;
        _rows.Move(idx, idx + 1);
        RefreshIndices(idx + 1);
    }

    private void MoveFirst_Click(object sender, RoutedEventArgs e)
    {
        int idx = PageList.SelectedIndex;
        if (idx <= 0) return;
        _rows.Move(idx, 0);
        RefreshIndices(0);
    }

    private void MoveLast_Click(object sender, RoutedEventArgs e)
    {
        int idx = PageList.SelectedIndex;
        if (idx < 0 || idx >= _rows.Count - 1) return;
        _rows.Move(idx, _rows.Count - 1);
        RefreshIndices(_rows.Count - 1);
    }

    private void ReverseAll_Click(object sender, RoutedEventArgs e)
    {
        var reversed = _rows.Reverse().ToList();
        _rows.Clear();
        foreach (var r in reversed) _rows.Add(r);
        RefreshIndices(0);
    }

    private void RotateCw_Click(object sender, RoutedEventArgs e) => RotateSelected(90);
    private void RotateCcw_Click(object sender, RoutedEventArgs e) => RotateSelected(-90);

    private void RotateSelected(int delta)
    {
        var selected = GetSelectedRowsInOrder();
        if (selected.Count == 0) return;
        foreach (var row in selected)
            row.Item.RotationDelta = (row.Item.RotationDelta + delta + 360) % 360;
        RefreshIndices();
    }

    private void Duplicate_Click(object sender, RoutedEventArgs e)
    {
        var selected = GetSelectedRowsInOrder();
        if (selected.Count == 0) return;
        int insertAt = _rows.IndexOf(selected[^1]) + 1;
        foreach (var row in selected)
        {
            var src = row.Item;
            var copy = new PageRestructureItem
            {
                SourceFilePath = src.SourceFilePath,
                SourcePageIndexZeroBased = src.SourcePageIndexZeroBased,
                RotationDelta = src.RotationDelta,
                IsBlankPage = src.IsBlankPage,
                DisplayLabel = src.DisplayLabel + " (Copy)"
            };
            _rows.Insert(insertAt++, new OrganizePageRow(copy, insertAt, row.Thumbnail));
        }
        RefreshIndices(insertAt - 1);
    }

    private void ExtractSelected_Click(object sender, RoutedEventArgs e)
    {
        var selected = GetSelectedRowsInOrder();
        if (selected.Count == 0)
        {
            System.Windows.MessageBox.Show("Select one or more page thumbnails to extract.", "Extract Pages", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var save = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Save Extracted Pages As PDF",
            Filter = "PDF Document (*.pdf)|*.pdf",
            FileName = $"{Path.GetFileNameWithoutExtension(_sourcePath)}_extracted_{selected.Count}p.pdf"
        };
        if (save.ShowDialog() != true) return;

        try
        {
            _tools.RestructurePdf(selected.Select(r => r.Item), save.FileName);
            System.Windows.MessageBox.Show($"Extracted {selected.Count} page(s) to:\n{save.FileName}", "Pages Extracted", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Could not extract pages:\n{ex.Message}", "Extract Pages", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void InsertBlank_Click(object sender, RoutedEventArgs e)
    {
        int idx = PageList.SelectedIndex < 0 ? _rows.Count : PageList.SelectedIndex + 1;
        var blank = new PageRestructureItem { IsBlankPage = true, DisplayLabel = "Blank A4" };
        _rows.Insert(idx, new OrganizePageRow(blank, idx + 1));
        RefreshIndices(idx);
    }

    private void InsertPdf_Click(object sender, RoutedEventArgs e)
    {
        var pick = new Microsoft.Win32.OpenFileDialog { Title = "Select PDF to Insert Pages From", Filter = "PDF Documents (*.pdf)|*.pdf" };
        if (pick.ShowDialog() != true) return;
        var v = SecurityService.ValidatePdfFile(pick.FileName);
        if (!v.IsValid) { System.Windows.MessageBox.Show(v.Message, "Security Check", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

        int otherCount = _renderer.GetPageCount(pick.FileName);
        int insertAt = PageList.SelectedIndex < 0 ? _rows.Count : PageList.SelectedIndex + 1;
        string shortName = Path.GetFileNameWithoutExtension(pick.FileName);
        var addedRows = new List<OrganizePageRow>();
        for (int i = 0; i < otherCount; i++)
        {
            var item = new PageRestructureItem
            {
                SourceFilePath = pick.FileName,
                SourcePageIndexZeroBased = i,
                DisplayLabel = $"{shortName} p.{i + 1}"
            };
            var row = new OrganizePageRow(item, insertAt + i + 1);
            _rows.Insert(insertAt + i, row);
            addedRows.Add(row);
        }
        RefreshIndices(insertAt);
        _ = LoadThumbnailsAsync(addedRows, _thumbCts.Token);
    }

    private void DeleteSelected_Click(object sender, RoutedEventArgs e)
    {
        var selected = GetSelectedRowsInOrder();
        if (selected.Count == 0) return;
        if (_rows.Count - selected.Count < 1)
        {
            System.Windows.MessageBox.Show("A PDF must have at least one remaining page.", "Organize Pages", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        int firstIdx = _rows.IndexOf(selected[0]);
        foreach (var row in selected) _rows.Remove(row);
        RefreshIndices(Math.Min(firstIdx, _rows.Count - 1));
    }

    private void ApplyInPlace_Click(object sender, RoutedEventArgs e) { ApplyInPlace = true; DialogResult = true; }
    private void SaveAsCopy_Click(object sender, RoutedEventArgs e) { ApplyInPlace = false; DialogResult = true; }
    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
