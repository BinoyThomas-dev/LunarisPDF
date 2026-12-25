using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using LunarisPDF.Models;
using LunarisPDF.Services;

namespace LunarisPDF.Dialogs;

public partial class FormDesignerDialog : Window
{
    private readonly string _pdfPath;
    private readonly PdfRenderService _renderService;
    private readonly PdfFormDesignerService _designerService = new();
    private readonly int _pageCount;
    private readonly List<DesignedFormField> _fields = new();

    private int _currentPageZeroBased;
    private DesignedFormField? _selectedField;
    private bool _suppressPropEvents;

    private bool _isDrawing;
    private System.Windows.Point _dragStart;
    private System.Windows.Shapes.Rectangle? _draftRect;

    public string? SavedOutputPath { get; private set; }

    public FormDesignerDialog(string pdfPath, PdfRenderService renderService, int pageCount, int initialPageZeroBased = 0)
    {
        InitializeComponent();
        _pdfPath = pdfPath;
        _renderService = renderService;
        _pageCount = Math.Max(1, pageCount);
        _currentPageZeroBased = Math.Clamp(initialPageZeroBased, 0, _pageCount - 1);

        RenderCurrentPage();
    }

    private void RenderCurrentPage()
    {
        try
        {
            var bmp = _renderService.RenderPage(_pdfPath, _currentPageZeroBased, 1.35, ReadingMode.Daylight);
            PagePreviewImage.Source = bmp;
            FieldOverlayCanvas.Width = bmp.PixelWidth;
            FieldOverlayCanvas.Height = bmp.PixelHeight;
            PageIndicatorText.Text = $"Page {_currentPageZeroBased + 1} / {_pageCount}";
            RedrawOverlay();
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Preview error: {ex.Message}";
        }
    }

    private void RedrawOverlay()
    {
        FieldOverlayCanvas.Children.Clear();
        double cw = FieldOverlayCanvas.Width;
        double ch = FieldOverlayCanvas.Height;
        if (double.IsNaN(cw) || cw <= 0 || double.IsNaN(ch) || ch <= 0) return;

        foreach (var field in _fields.Where(f => f.PageIndexZeroBased == _currentPageZeroBased))
        {
            bool isSel = ReferenceEquals(field, _selectedField);
            var border = new Border
            {
                Width = Math.Max(18, field.NormWidth * cw),
                Height = Math.Max(16, field.NormHeight * ch),
                Background = new SolidColorBrush(isSel
                    ? System.Windows.Media.Color.FromArgb(72, 37, 99, 235)
                    : System.Windows.Media.Color.FromArgb(46, 37, 99, 235)),
                BorderBrush = new SolidColorBrush(isSel
                    ? System.Windows.Media.Color.FromRgb(29, 78, 216)
                    : System.Windows.Media.Color.FromRgb(59, 130, 246)),
                BorderThickness = new Thickness(isSel ? 2.2 : 1.3),
                CornerRadius = new CornerRadius(3),
                Cursor = System.Windows.Input.Cursors.Hand,
                Tag = field
            };

            string badge = field.FieldType switch
            {
                DesignerFieldType.CheckBox => "[x] " + field.Name,
                DesignerFieldType.ComboBox => field.Name + " [v]",
                DesignerFieldType.SignatureBox => "Sign: " + field.Name,
                DesignerFieldType.MultilineText => field.Name + " (multiline)",
                _ => field.Name
            };

            border.Child = new TextBlock
            {
                Text = badge,
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(18, 42, 108)),
                Margin = new Thickness(4, 1, 4, 1),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            border.MouseLeftButtonDown += (s, ev) =>
            {
                ev.Handled = true;
                SelectField(field);
            };

            Canvas.SetLeft(border, field.NormX * cw);
            Canvas.SetTop(border, field.NormY * ch);
            FieldOverlayCanvas.Children.Add(border);
        }

        RefreshFieldList();
    }

    private void RefreshFieldList()
    {
        FieldsCountHeader.Text = $"Placed Fields ({_fields.Count})";
        _suppressPropEvents = true;
        PlacedFieldsList.ItemsSource = null;
        PlacedFieldsList.ItemsSource = _fields;
        PlacedFieldsList.SelectedItem = _selectedField;
        _suppressPropEvents = false;
    }

    private void SelectField(DesignedFormField? field)
    {
        _selectedField = field;
        _suppressPropEvents = true;
        if (field == null)
        {
            InspectorPanel.IsEnabled = false;
            PropNameBox.Text = "";
            PropDefaultBox.Text = "";
            PropOptionsBox.Text = "";
            PropTooltipBox.Text = "";
            PropFontSizeBox.Text = "10";
            PropRequiredCheck.IsChecked = false;
        }
        else
        {
            InspectorPanel.IsEnabled = true;
            PropNameBox.Text = field.Name;
            PropDefaultBox.Text = field.DefaultValue;
            PropOptionsBox.Text = field.OptionsCsv;
            PropOptionsBox.IsEnabled = field.FieldType == DesignerFieldType.ComboBox;
            PropTooltipBox.Text = field.Tooltip;
            PropFontSizeBox.Text = field.FontSize.ToString("0.#");
            PropRequiredCheck.IsChecked = field.Required;
        }
        _suppressPropEvents = false;
        RedrawOverlay();
    }

    private DesignerFieldType CurrentPaletteType()
    {
        string tag = (FieldTypeCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "TextBox";
        return Enum.TryParse<DesignerFieldType>(tag, out var parsed) ? parsed : DesignerFieldType.TextBox;
    }

    private void Canvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(FieldOverlayCanvas);
        _isDrawing = true;
        FieldOverlayCanvas.CaptureMouse();

        _draftRect = new System.Windows.Shapes.Rectangle
        {
            Stroke = new SolidColorBrush(System.Windows.Media.Color.FromRgb(29, 78, 216)),
            StrokeThickness = 1.6,
            StrokeDashArray = new DoubleCollection { 4, 2 },
            Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 59, 130, 246)),
            Width = 2,
            Height = 2
        };
        Canvas.SetLeft(_draftRect, _dragStart.X);
        Canvas.SetTop(_draftRect, _dragStart.Y);
        FieldOverlayCanvas.Children.Add(_draftRect);
    }

    private void Canvas_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_isDrawing || _draftRect == null) return;
        var pos = e.GetPosition(FieldOverlayCanvas);
        double x = Math.Min(_dragStart.X, pos.X);
        double y = Math.Min(_dragStart.Y, pos.Y);
        double w = Math.Abs(pos.X - _dragStart.X);
        double h = Math.Abs(pos.Y - _dragStart.Y);
        Canvas.SetLeft(_draftRect, x);
        Canvas.SetTop(_draftRect, y);
        _draftRect.Width = w;
        _draftRect.Height = h;
    }

    private void Canvas_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDrawing) return;
        _isDrawing = false;
        FieldOverlayCanvas.ReleaseMouseCapture();

        var pos = e.GetPosition(FieldOverlayCanvas);
        double cw = Math.Max(1, FieldOverlayCanvas.Width);
        double ch = Math.Max(1, FieldOverlayCanvas.Height);

        double x = Math.Min(_dragStart.X, pos.X);
        double y = Math.Min(_dragStart.Y, pos.Y);
        double w = Math.Abs(pos.X - _dragStart.X);
        double h = Math.Abs(pos.Y - _dragStart.Y);

        var type = CurrentPaletteType();
        if (w < 14 && h < 14)
        {
            // Click-to-place default sensible field size
            w = type == DesignerFieldType.CheckBox ? 22 : (type == DesignerFieldType.SignatureBox ? 180 : 160);
            h = type == DesignerFieldType.CheckBox ? 22 : (type == DesignerFieldType.MultilineText ? 72 : 28);
        }

        string prefix = type switch
        {
            DesignerFieldType.CheckBox => "checkbox",
            DesignerFieldType.ComboBox => "dropdown",
            DesignerFieldType.SignatureBox => "signature",
            DesignerFieldType.MultilineText => "notes",
            _ => "text_field"
        };

        var field = new DesignedFormField
        {
            Name = $"{prefix}_{_fields.Count + 1}",
            FieldType = type,
            PageIndexZeroBased = _currentPageZeroBased,
            NormX = Math.Clamp(x / cw, 0.0, 0.96),
            NormY = Math.Clamp(y / ch, 0.0, 0.96),
            NormWidth = Math.Clamp(w / cw, 0.02, 1.0 - x / cw),
            NormHeight = Math.Clamp(h / ch, 0.018, 1.0 - y / ch)
        };

        _fields.Add(field);
        StatusText.Text = $"Added {field.Name} on page {_currentPageZeroBased + 1}. Total fields: {_fields.Count}.";
        SelectField(field);
    }

    private void PropChanged(object sender, RoutedEventArgs e)
    {
        if (_suppressPropEvents || _selectedField == null) return;
        _selectedField.Name = string.IsNullOrWhiteSpace(PropNameBox.Text) ? "field" : PropNameBox.Text.Trim();
        _selectedField.DefaultValue = PropDefaultBox.Text;
        _selectedField.OptionsCsv = PropOptionsBox.Text;
        _selectedField.Tooltip = PropTooltipBox.Text.Trim();
        if (double.TryParse(PropFontSizeBox.Text.Trim(), out double fs))
            _selectedField.FontSize = Math.Clamp(fs, 6, 36);
        _selectedField.Required = PropRequiredCheck.IsChecked == true;
        RedrawOverlay();
    }

    private void PlacedFieldsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressPropEvents) return;
        if (PlacedFieldsList.SelectedItem is DesignedFormField f)
        {
            if (f.PageIndexZeroBased != _currentPageZeroBased)
            {
                _currentPageZeroBased = f.PageIndexZeroBased;
                RenderCurrentPage();
            }
            SelectField(f);
        }
    }

    private void DeleteSelected_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedField == null) return;
        _fields.Remove(_selectedField);
        SelectField(null);
        StatusText.Text = $"Field removed. Remaining: {_fields.Count}.";
    }

    private void ClearPage_Click(object sender, RoutedEventArgs e)
    {
        _fields.RemoveAll(f => f.PageIndexZeroBased == _currentPageZeroBased);
        SelectField(null);
        StatusText.Text = $"Cleared all fields on page {_currentPageZeroBased + 1}.";
    }

    private void PrevPage_Click(object sender, RoutedEventArgs e)
    {
        if (_currentPageZeroBased > 0)
        {
            _currentPageZeroBased--;
            SelectField(null);
            RenderCurrentPage();
        }
    }

    private void NextPage_Click(object sender, RoutedEventArgs e)
    {
        if (_currentPageZeroBased < _pageCount - 1)
        {
            _currentPageZeroBased++;
            SelectField(null);
            RenderCurrentPage();
        }
    }

    private void SaveFillablePdf_Click(object sender, RoutedEventArgs e)
    {
        if (_fields.Count == 0)
        {
            System.Windows.MessageBox.Show(this,
                "Draw at least one form field on a page before saving.",
                "No Fields Placed", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        string baseName = System.IO.Path.GetFileNameWithoutExtension(_pdfPath);
        string dir = System.IO.Path.GetDirectoryName(_pdfPath) ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var saveDlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Save Fillable AcroForm PDF",
            InitialDirectory = dir,
            FileName = $"{baseName}_fillable.pdf",
            Filter = "PDF Document (*.pdf)|*.pdf"
        };
        if (saveDlg.ShowDialog(this) != true) return;

        try
        {
            _designerService.SaveDesignedFields(_pdfPath, saveDlg.FileName, _fields);
            SavedOutputPath = saveDlg.FileName;
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(this,
                $"Could not save fillable PDF:\n{ex.Message}",
                "Form Designer Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
