using System.Windows;
using LunarisPDF.Helpers;
using LunarisPDF.Services;

namespace LunarisPDF.Dialogs;

public partial class ReadAloudDialog : Window
{
    private readonly PdfSpeechService _speech = new();
    private readonly Func<int, string> _getPageText;
    private readonly int _totalPages;
    private int _currentPage;

    public ReadAloudDialog(int startPage, int totalPages, Func<int, string> getPageText)
    {
        InitializeComponent();
        Loaded += (_, _) => WindowsThemeHelper.ApplyWindowTheme(this, App.IsDarkTheme);
        Closed += (_, _) => _speech.Dispose();

        _currentPage = Math.Clamp(startPage, 1, Math.Max(1, totalPages));
        _totalPages = Math.Max(1, totalPages);
        _getPageText = getPageText;

        var voices = PdfSpeechService.GetInstalledVoices();
        VoiceCombo.ItemsSource = voices;
        if (voices.Count > 0) VoiceCombo.SelectedIndex = 0;

        _speech.PlaybackCompleted += (_, _) => Dispatcher.Invoke(() =>
        {
            StatusLabel.Text = $"Finished page {_currentPage}.";
            PauseBtn.Content = "Pause";
        });

        LoadCurrentPageText();
    }

    private void LoadCurrentPageText()
    {
        HeaderTitle.Text = $"Read Aloud \u2014 Page {_currentPage} of {_totalPages}";
        string txt = (_getPageText(_currentPage) ?? string.Empty).Trim();
        PageTextPreview.Text = string.IsNullOrWhiteSpace(txt)
            ? "(No selectable text found on this page. Tip: Run Offline OCR first for scanned PDFs.)"
            : txt;
        StatusLabel.Text = "Ready";
    }

    private void SpeedSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (SpeedLabel != null)
            SpeedLabel.Text = $"Speed: {SpeedSlider.Value:F1}x";
    }

    private async void Play_Click(object sender, RoutedEventArgs e)
    {
        string txt = (_getPageText(_currentPage) ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(txt))
        {
            StatusLabel.Text = "No text on this page.";
            return;
        }
        try
        {
            StatusLabel.Text = $"Reading page {_currentPage}...";
            PauseBtn.Content = "Pause";
            string? voiceId = (VoiceCombo.SelectedItem as VoiceChoice)?.Id;
            await _speech.SpeakAsync(txt, voiceId, SpeedSlider.Value);
        }
        catch (Exception ex)
        {
            StatusLabel.Text = "Speech error.";
            System.Windows.MessageBox.Show(ex.Message, "Read Aloud", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Pause_Click(object sender, RoutedEventArgs e)
    {
        bool paused = _speech.TogglePause();
        PauseBtn.Content = paused ? "Resume" : "Pause";
        StatusLabel.Text = paused ? "Paused" : $"Reading page {_currentPage}...";
    }

    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        _speech.Stop();
        PauseBtn.Content = "Pause";
        StatusLabel.Text = "Stopped";
    }

    private void PrevPage_Click(object sender, RoutedEventArgs e)
    {
        if (_currentPage <= 1) return;
        _speech.Stop();
        _currentPage--;
        LoadCurrentPageText();
    }

    private void NextPage_Click(object sender, RoutedEventArgs e)
    {
        if (_currentPage >= _totalPages) return;
        _speech.Stop();
        _currentPage++;
        LoadCurrentPageText();
    }
}
