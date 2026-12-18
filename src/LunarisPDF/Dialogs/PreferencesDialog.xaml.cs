using System.Windows;
using System.Windows.Controls;
using LunarisPDF.Helpers;
using LunarisPDF.Models;
using LunarisPDF.Services;

namespace LunarisPDF.Dialogs;

public partial class PreferencesDialog : Window
{
    private readonly AppSettings _settings;
    public bool RecentCleared { get; private set; }

    public PreferencesDialog(AppSettings settings)
    {
        InitializeComponent();
        _settings = settings;
        ThemeCombo.SelectedIndex = settings.Theme == AppThemeMode.Light ? 1 : 0;
        ChkAutoSave.IsChecked = settings.AutoSaveEnabled;
        SelectInterval(settings.AutoSaveIntervalMinutes);
        ChkRestoreSession.IsChecked = settings.RestoreSessionOnStartup;
        ChkTwoPage.IsChecked = settings.TwoPageView;
        ChkAutoUpdates.IsChecked = settings.AutoCheckUpdates;
        if (StoreEnvironmentService.IsMicrosoftStoreInstall)
            ChkAutoUpdates.Visibility = Visibility.Collapsed;

        RefreshOfficeStatus();
        SourceInitialized += (_, _) => WindowsThemeHelper.ApplyWindowTheme(this, App.IsDarkTheme);
    }

    private void RefreshOfficeStatus()
    {
        bool connected = OfficeAddinRegistrationService.IsRegistered();
        OfficeStatusText.Text = connected
            ? "Connected: 'Lunaris PDF' ribbon tab is registered for Word, Excel, and PowerPoint."
            : "Not connected: Add a native 'Lunaris PDF' tab to Microsoft Word, Excel, and PowerPoint (100% offline, no admin needed).";
        ConnectOfficeBtn.IsEnabled = !connected;
        DisconnectOfficeBtn.IsEnabled = connected;
    }

    private void ConnectOffice_Click(object sender, RoutedEventArgs e)
    {
        var (ok, msg) = OfficeAddinRegistrationService.RegisterCurrentUser();
        RefreshOfficeStatus();
        System.Windows.MessageBox.Show(msg, "Microsoft Office Integration", MessageBoxButton.OK, ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    private void DisconnectOffice_Click(object sender, RoutedEventArgs e)
    {
        var (ok, msg) = OfficeAddinRegistrationService.UnregisterCurrentUser();
        RefreshOfficeStatus();
        System.Windows.MessageBox.Show(msg, "Microsoft Office Integration", MessageBoxButton.OK, ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    private void SelectInterval(int minutes)
    {
        for (int i = 0; i < AutoSaveIntervalCombo.Items.Count; i++)
        {
            if (AutoSaveIntervalCombo.Items[i] is ComboBoxItem item &&
                int.TryParse(item.Tag?.ToString(), out int val) && val == minutes)
            {
                AutoSaveIntervalCombo.SelectedIndex = i;
                return;
            }
        }
        AutoSaveIntervalCombo.SelectedIndex = 1;
    }

    private void ClearRecent_Click(object sender, RoutedEventArgs e)
    {
        _settings.RecentFiles.Clear();
        RecentCleared = true;
        System.Windows.MessageBox.Show("Recent files cleared.", "Preferences", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        _settings.Theme = ThemeCombo.SelectedIndex == 1 ? AppThemeMode.Light : AppThemeMode.Dark;
        _settings.AutoSaveEnabled = ChkAutoSave.IsChecked == true;
        if (AutoSaveIntervalCombo.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int mins))
            _settings.AutoSaveIntervalMinutes = Math.Clamp(mins, 1, 60);
        _settings.RestoreSessionOnStartup = ChkRestoreSession.IsChecked == true;
        _settings.TwoPageView = ChkTwoPage.IsChecked == true;
        _settings.AutoCheckUpdates = ChkAutoUpdates.IsChecked == true;
        _settings.Save();
        App.ApplyTheme(_settings.Theme);
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
