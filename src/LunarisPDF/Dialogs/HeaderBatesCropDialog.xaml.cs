using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using LunarisPDF.Helpers;
using LunarisPDF.Services;

namespace LunarisPDF.Dialogs;

public partial class HeaderBatesCropDialog : Window
{
    public bool IsCropMode { get; private set; }
    public HeaderFooterBatesOptions? HeaderOptions { get; private set; }
    public double CropTopPt { get; private set; }
    public double CropBottomPt { get; private set; }
    public double CropLeftPt { get; private set; }
    public double CropRightPt { get; private set; }
    public string CropRange { get; private set; } = string.Empty;

    public HeaderBatesCropDialog(bool startOnCropTab = false)
    {
        InitializeComponent();
        Loaded += (_, _) => WindowsThemeHelper.ApplyWindowTheme(this, App.IsDarkTheme);
        if (startOnCropTab) LayoutTabs.SelectedIndex = 1;
    }

    private void ApplyHeaders_Click(object sender, RoutedEventArgs e)
    {
        int.TryParse(BatesStartBox.Text.Trim(), out int startNum);
        if (!int.TryParse(BatesDigitsBox.Text.Trim(), out int digits)) digits = 6;
        if (!double.TryParse(FontSizeBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double fs)) fs = 9.5;
        string corner = (BatesCornerCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "BottomRight";

        HeaderOptions = new HeaderFooterBatesOptions
        {
            HeaderLeft = HeaderLeftBox.Text,
            HeaderCenter = HeaderCenterBox.Text,
            HeaderRight = HeaderRightBox.Text,
            FooterLeft = FooterLeftBox.Text,
            FooterCenter = FooterCenterBox.Text,
            FooterRight = FooterRightBox.Text,
            EnableBates = EnableBatesCheck.IsChecked == true,
            BatesPrefix = BatesPrefixBox.Text,
            BatesStartNumber = Math.Max(0, startNum),
            BatesDigits = Math.Clamp(digits, 3, 10),
            BatesCorner = corner,
            FontSize = Math.Clamp(fs, 7.0, 18.0),
            PageRangeExpression = HfRangeBox.Text.Trim()
        };
        IsCropMode = false;
        DialogResult = true;
    }

    private void ApplyCrop_Click(object sender, RoutedEventArgs e)
    {
        double.TryParse(CropTopBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double t);
        double.TryParse(CropBottomBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double b);
        double.TryParse(CropLeftBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double l);
        double.TryParse(CropRightBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double r);
        CropTopPt = Math.Max(0, t);
        CropBottomPt = Math.Max(0, b);
        CropLeftPt = Math.Max(0, l);
        CropRightPt = Math.Max(0, r);
        CropRange = CropRangeBox.Text.Trim();
        IsCropMode = true;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
