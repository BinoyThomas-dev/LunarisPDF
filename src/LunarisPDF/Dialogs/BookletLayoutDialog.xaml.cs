using System.Windows;
using LunarisPDF.Helpers;
using LunarisPDF.Services;

namespace LunarisPDF.Dialogs;

public partial class BookletLayoutDialog : Window
{
    public BookletLayoutMode SelectedMode { get; private set; } = BookletLayoutMode.TwoUpLandscape;
    public bool DrawPageBorders => BorderCheck.IsChecked == true;

    public BookletLayoutDialog()
    {
        InitializeComponent();
        Loaded += (_, _) => WindowsThemeHelper.ApplyWindowTheme(this, App.IsDarkTheme);
    }

    private void Create_Click(object sender, RoutedEventArgs e)
    {
        if (FourUpRadio.IsChecked == true) SelectedMode = BookletLayoutMode.FourUpGrid;
        else if (BookletRadio.IsChecked == true) SelectedMode = BookletLayoutMode.SaddleStitchBooklet;
        else SelectedMode = BookletLayoutMode.TwoUpLandscape;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
