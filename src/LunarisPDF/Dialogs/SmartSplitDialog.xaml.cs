using System.IO;
using System.Windows;
using LunarisPDF.Helpers;

namespace LunarisPDF.Dialogs;

public enum SmartSplitChoice { ByBookmarks, EveryNPages, SinglePages }

public partial class SmartSplitDialog : Window
{
    public SmartSplitChoice SelectedChoice { get; private set; }
    public int PagesPerChunk { get; private set; } = 5;
    public string OutputDirectory => OutputDirBox.Text.Trim();

    public SmartSplitDialog(string filePath, int pageCount)
    {
        InitializeComponent();
        Loaded += (_, _) => WindowsThemeHelper.ApplyWindowTheme(this, App.IsDarkTheme);
        string name = Path.GetFileName(filePath);
        DocInfoText.Text = $"{name} ({pageCount} pages) \u2014 split into separate PDFs without modifying the original.";
        OutputDirBox.Text = Path.Combine(Path.GetDirectoryName(filePath) ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            $"{Path.GetFileNameWithoutExtension(filePath)}_Split");
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        using var fbd = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Choose output folder for split PDFs",
            UseDescriptionForTitle = true
        };
        if (fbd.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            OutputDirBox.Text = fbd.SelectedPath;
    }

    private void Run_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(OutputDirBox.Text))
        {
            System.Windows.MessageBox.Show("Please select an output folder.", "Smart Split", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        if (ByBookmarksRadio.IsChecked == true) SelectedChoice = SmartSplitChoice.ByBookmarks;
        else if (EveryNRadio.IsChecked == true)
        {
            SelectedChoice = SmartSplitChoice.EveryNPages;
            PagesPerChunk = int.TryParse(ChunkSizeBox.Text.Trim(), out int n) ? Math.Max(1, n) : 5;
        }
        else SelectedChoice = SmartSplitChoice.SinglePages;

        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
