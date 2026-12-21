using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using LunarisPDF.Helpers;
using LunarisPDF.Services;

namespace LunarisPDF.Dialogs;

public partial class MarkupStudioDialog : Window
{
    private readonly List<MarkupStrokeItem> _strokes = new();
    private readonly List<UIElement> _renderedVisuals = new();
    private bool _isDrawing;
    private System.Windows.Point _startPt;
    private List<(double X, double Y)>? _activeNormalizedPoints;
    private Polyline? _activePolyline;
    private Shape? _activePreviewShape;
    private string? _selectedImagePath;

    public IReadOnlyList<MarkupStrokeItem> Strokes => _strokes;
    public bool SaveInPlace { get; private set; }
    public bool SaveAsCopy { get; private set; }

    public MarkupStudioDialog(BitmapSource pageImage, int pageNumber)
    {
        InitializeComponent();
        Loaded += (_, _) => WindowsThemeHelper.ApplyWindowTheme(this, App.IsDarkTheme);
        TitleLabel.Text = $"Draw, Whiteout, Stamp & Image Studio \u2014 Page {pageNumber}";
        PageBackgroundImage.Source = pageImage;
        PageBackgroundImage.SizeChanged += (_, _) =>
        {
            DrawOverlayCanvas.Width = PageBackgroundImage.ActualWidth;
            DrawOverlayCanvas.Height = PageBackgroundImage.ActualHeight;
        };
    }

    private MarkupToolKind GetSelectedTool()
    {
        string tag = (ToolCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "FreehandPen";
        return Enum.TryParse<MarkupToolKind>(tag, out var t) ? t : MarkupToolKind.FreehandPen;
    }

    private void ToolCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (StampOptionsPanel == null || ImageOptionsPanel == null) return;
        var tool = GetSelectedTool();
        StampOptionsPanel.Visibility = tool == MarkupToolKind.Stamp ? Visibility.Visible : Visibility.Collapsed;
        ImageOptionsPanel.Visibility = tool == MarkupToolKind.ImageInsert ? Visibility.Visible : Visibility.Collapsed;
    }

    private void PickImage_Click(object sender, RoutedEventArgs e)
    {
        var pick = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Choose Image to Insert on Page",
            Filter = "Image Files (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp"
        };
        if (pick.ShowDialog() != true) return;
        _selectedImagePath = pick.FileName;
        PickedImageLabel.Text = System.IO.Path.GetFileName(pick.FileName);
    }

    private (byte R, byte G, byte B) GetSelectedRgb()
    {
        string tag = (ColorCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "37,99,235";
        var parts = tag.Split(',');
        if (parts.Length == 3 &&
            byte.TryParse(parts[0], out byte r) &&
            byte.TryParse(parts[1], out byte g) &&
            byte.TryParse(parts[2], out byte b))
            return (r, g, b);
        return (37, 99, 235);
    }

    private void Canvas_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (DrawOverlayCanvas.ActualWidth < 10 || DrawOverlayCanvas.ActualHeight < 10) return;

        var tool = GetSelectedTool();
        if (tool == MarkupToolKind.ImageInsert && (string.IsNullOrWhiteSpace(_selectedImagePath) || !File.Exists(_selectedImagePath)))
        {
            PickImage_Click(sender, e);
            if (string.IsNullOrWhiteSpace(_selectedImagePath) || !File.Exists(_selectedImagePath))
                return;
        }

        _isDrawing = true;
        _startPt = e.GetPosition(DrawOverlayCanvas);
        DrawOverlayCanvas.CaptureMouse();

        var (r, g, b) = GetSelectedRgb();
        double w = WidthSlider.Value;
        var brush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(tool == MarkupToolKind.Highlight ? (byte)95 : (byte)255, r, g, b));

        _activeNormalizedPoints = new List<(double X, double Y)>
        {
            (Math.Clamp(_startPt.X / DrawOverlayCanvas.ActualWidth, 0, 1),
             Math.Clamp(_startPt.Y / DrawOverlayCanvas.ActualHeight, 0, 1))
        };

        if (tool == MarkupToolKind.FreehandPen)
        {
            _activePolyline = new Polyline
            {
                Stroke = brush,
                StrokeThickness = w,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round
            };
            _activePolyline.Points.Add(_startPt);
            DrawOverlayCanvas.Children.Add(_activePolyline);
        }
        else if (tool is MarkupToolKind.Rectangle or MarkupToolKind.Highlight or MarkupToolKind.Whiteout or MarkupToolKind.Stamp or MarkupToolKind.ImageInsert)
        {
            var rect = new System.Windows.Shapes.Rectangle
            {
                Stroke = tool switch
                {
                    MarkupToolKind.Highlight => null,
                    MarkupToolKind.Whiteout => System.Windows.Media.Brushes.LightGray,
                    MarkupToolKind.ImageInsert => brush,
                    _ => brush
                },
                StrokeThickness = tool == MarkupToolKind.Highlight ? 0 : (tool == MarkupToolKind.Whiteout ? 1 : w),
                StrokeDashArray = tool is MarkupToolKind.Whiteout or MarkupToolKind.ImageInsert ? new DoubleCollection { 4, 2 } : null,
                Fill = tool switch
                {
                    MarkupToolKind.Highlight => brush,
                    MarkupToolKind.Whiteout => System.Windows.Media.Brushes.White,
                    MarkupToolKind.Stamp => new SolidColorBrush(System.Windows.Media.Color.FromArgb(30, r, g, b)),
                    _ => System.Windows.Media.Brushes.Transparent
                },
                Width = 1,
                Height = 1
            };
            Canvas.SetLeft(rect, _startPt.X);
            Canvas.SetTop(rect, _startPt.Y);
            _activePreviewShape = rect;
            DrawOverlayCanvas.Children.Add(rect);
        }
        else
        {
            var line = new Line
            {
                Stroke = brush,
                StrokeThickness = w,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                X1 = _startPt.X,
                Y1 = _startPt.Y,
                X2 = _startPt.X,
                Y2 = _startPt.Y
            };
            _activePreviewShape = line;
            DrawOverlayCanvas.Children.Add(line);
        }
    }

    private void Canvas_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_isDrawing || _activeNormalizedPoints == null) return;
        var pt = e.GetPosition(DrawOverlayCanvas);
        double cw = Math.Max(1, DrawOverlayCanvas.ActualWidth);
        double ch = Math.Max(1, DrawOverlayCanvas.ActualHeight);
        pt = new System.Windows.Point(Math.Clamp(pt.X, 0, cw), Math.Clamp(pt.Y, 0, ch));

        var tool = GetSelectedTool();
        if (tool == MarkupToolKind.FreehandPen && _activePolyline != null)
        {
            _activePolyline.Points.Add(pt);
            _activeNormalizedPoints.Add((pt.X / cw, pt.Y / ch));
        }
        else if (_activePreviewShape is System.Windows.Shapes.Rectangle rect)
        {
            double x = Math.Min(_startPt.X, pt.X);
            double y = Math.Min(_startPt.Y, pt.Y);
            rect.Width = Math.Max(2, Math.Abs(pt.X - _startPt.X));
            rect.Height = Math.Max(tool == MarkupToolKind.Highlight ? 12 : 2, Math.Abs(pt.Y - _startPt.Y));
            Canvas.SetLeft(rect, x);
            Canvas.SetTop(rect, y);
        }
        else if (_activePreviewShape is Line line)
        {
            line.X2 = pt.X;
            line.Y2 = tool is MarkupToolKind.Underline or MarkupToolKind.Strikethrough ? _startPt.Y : pt.Y;
        }
    }

    private void Canvas_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDrawing || _activeNormalizedPoints == null) return;
        _isDrawing = false;
        DrawOverlayCanvas.ReleaseMouseCapture();

        var pt = e.GetPosition(DrawOverlayCanvas);
        double cw = Math.Max(1, DrawOverlayCanvas.ActualWidth);
        double ch = Math.Max(1, DrawOverlayCanvas.ActualHeight);
        pt = new System.Windows.Point(Math.Clamp(pt.X, 0, cw), Math.Clamp(pt.Y, 0, ch));

        var tool = GetSelectedTool();
        var (r, g, b) = GetSelectedRgb();

        if (tool != MarkupToolKind.FreehandPen)
        {
            double endY = tool is MarkupToolKind.Underline or MarkupToolKind.Strikethrough ? _startPt.Y : pt.Y;
            _activeNormalizedPoints.Add((pt.X / cw, endY / ch));
        }

        if (_activeNormalizedPoints.Count >= 2)
        {
            string stampText = string.IsNullOrWhiteSpace(StampTextCombo.Text) ? "APPROVED" : StampTextCombo.Text.Trim();
            bool includeDate = StampDateCheck.IsChecked == true;

            _strokes.Add(new MarkupStrokeItem
            {
                Tool = tool,
                Alpha = tool == MarkupToolKind.Highlight ? (byte)95 : (byte)255,
                R = r,
                G = g,
                B = b,
                StrokeWidthPt = WidthSlider.Value,
                StampText = tool == MarkupToolKind.Stamp ? stampText : null,
                IncludeDate = tool == MarkupToolKind.Stamp && includeDate,
                ImagePath = tool == MarkupToolKind.ImageInsert ? _selectedImagePath : null,
                Points = _activeNormalizedPoints
            });

            UIElement? visual = _activePolyline ?? (UIElement?)_activePreviewShape;

            if (tool == MarkupToolKind.Stamp && _activePreviewShape is System.Windows.Shapes.Rectangle stampRect)
            {
                double x = Canvas.GetLeft(stampRect);
                double y = Canvas.GetTop(stampRect);
                double rw = Math.Max(90, stampRect.Width);
                double rh = Math.Max(34, stampRect.Height);
                DrawOverlayCanvas.Children.Remove(stampRect);

                var brush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b));
                var border = new Border
                {
                    Width = rw,
                    Height = rh,
                    BorderBrush = brush,
                    BorderThickness = new Thickness(2),
                    CornerRadius = new CornerRadius(5),
                    Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(26, r, g, b)),
                    RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
                    RenderTransform = new RotateTransform(-10),
                    Child = new TextBlock
                    {
                        Text = includeDate ? $"{stampText.ToUpperInvariant()}\n{DateTime.Now:yyyy-MM-dd}" : stampText.ToUpperInvariant(),
                        Foreground = brush,
                        FontWeight = FontWeights.Bold,
                        FontSize = Math.Clamp(rh * 0.28, 9, 18),
                        TextAlignment = TextAlignment.Center,
                        HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                Canvas.SetLeft(border, x);
                Canvas.SetTop(border, y);
                DrawOverlayCanvas.Children.Add(border);
                visual = border;
            }
            else if (tool == MarkupToolKind.ImageInsert && _activePreviewShape is System.Windows.Shapes.Rectangle imgRect && !string.IsNullOrWhiteSpace(_selectedImagePath))
            {
                double x = Canvas.GetLeft(imgRect);
                double y = Canvas.GetTop(imgRect);
                double rw = Math.Max(24, imgRect.Width);
                double rh = Math.Max(24, imgRect.Height);
                DrawOverlayCanvas.Children.Remove(imgRect);

                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(_selectedImagePath, UriKind.Absolute);
                bmp.EndInit();
                bmp.Freeze();

                var imgEl = new System.Windows.Controls.Image { Source = bmp, Width = rw, Height = rh, Stretch = Stretch.Fill };
                Canvas.SetLeft(imgEl, x);
                Canvas.SetTop(imgEl, y);
                DrawOverlayCanvas.Children.Add(imgEl);
                visual = imgEl;
            }

            if (visual != null) _renderedVisuals.Add(visual);
        }
        else
        {
            if (_activePolyline != null) DrawOverlayCanvas.Children.Remove(_activePolyline);
            if (_activePreviewShape != null) DrawOverlayCanvas.Children.Remove(_activePreviewShape);
        }

        _activePolyline = null;
        _activePreviewShape = null;
        _activeNormalizedPoints = null;
        StrokeCountText.Text = $"{_strokes.Count} item(s)";
    }

    private void UndoStroke_Click(object sender, RoutedEventArgs e)
    {
        if (_strokes.Count == 0) return;
        _strokes.RemoveAt(_strokes.Count - 1);
        if (_renderedVisuals.Count > 0)
        {
            var last = _renderedVisuals[^1];
            _renderedVisuals.RemoveAt(_renderedVisuals.Count - 1);
            DrawOverlayCanvas.Children.Remove(last);
        }
        StrokeCountText.Text = $"{_strokes.Count} item(s)";
    }

    private void ClearAll_Click(object sender, RoutedEventArgs e)
    {
        _strokes.Clear();
        _renderedVisuals.Clear();
        DrawOverlayCanvas.Children.Clear();
        StrokeCountText.Text = "0 items";
    }

    private void ApplyInPlace_Click(object sender, RoutedEventArgs e)
    {
        if (_strokes.Count == 0)
        {
            System.Windows.MessageBox.Show("Draw or place at least one item on the page first.", "Markup Studio", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        SaveInPlace = true;
        DialogResult = true;
    }

    private void SaveCopy_Click(object sender, RoutedEventArgs e)
    {
        if (_strokes.Count == 0)
        {
            System.Windows.MessageBox.Show("Draw or place at least one item on the page first.", "Markup Studio", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        SaveAsCopy = true;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
