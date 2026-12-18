using System.Windows;
using System.Windows.Controls;
using LunarisPDF.Helpers;
using LunarisPDF.Services;

namespace LunarisPDF.Dialogs;

public partial class OcrOptionsDialog : Window
{
    public bool UseSearchableLayer => SearchableLayerRadio.IsChecked == true;
    public bool ExportTxtSidecar => ExportTxtCheck.IsChecked == true;
    public string? SelectedLanguageTag => (LanguageCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString();
    public bool ApplyInPlace { get; private set; }

    public OcrOptionsDialog()
    {
        InitializeComponent();
        Loaded += (_, _) => WindowsThemeHelper.ApplyWindowTheme(this, App.IsDarkTheme);

        LanguageCombo.Items.Add(new ComboBoxItem { Content = "Auto (Windows User Profile Language)", Tag = "" });
        foreach (var (tag, name) in PdfOcrService.GetAvailableOcrLanguages())
            LanguageCombo.Items.Add(new ComboBoxItem { Content = name, Tag = tag });
        LanguageCombo.SelectedIndex = 0;
    }

    private void RunInPlace_Click(object sender, RoutedEventArgs e)
    {
        ApplyInPlace = true;
        DialogResult = true;
    }

    private void SaveCopy_Click(object sender, RoutedEventArgs e)
    {
        ApplyInPlace = false;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
