using System.Text;
using System.Windows;
using LunarisPDF.Helpers;
using LunarisPDF.Services;

namespace LunarisPDF.Dialogs;

public partial class PrivacySanitizerDialog : Window
{
    public bool RequestedSanitize { get; private set; }
    public bool RequestedArchivalExport { get; private set; }
    public bool ClearTitle => ClearTitleCheck.IsChecked == true;
    public bool StripActions => StripActionsCheck.IsChecked == true;

    public PrivacySanitizerDialog(PdfPrivacyReport report)
    {
        InitializeComponent();
        Loaded += (_, _) => WindowsThemeHelper.ApplyWindowTheme(this, App.IsDarkTheme);

        var sb = new StringBuilder();
        sb.AppendLine($"Title: {(string.IsNullOrWhiteSpace(report.Title) ? "(empty)" : report.Title)}");
        sb.AppendLine($"Author: {(string.IsNullOrWhiteSpace(report.Author) ? "(empty)" : report.Author)}");
        sb.AppendLine($"Subject / Keywords: {(string.IsNullOrWhiteSpace(report.Subject) ? "(none)" : report.Subject)} / {(string.IsNullOrWhiteSpace(report.Keywords) ? "(none)" : report.Keywords)}");
        sb.AppendLine($"Creator / Producer: {(string.IsNullOrWhiteSpace(report.Creator) ? "(none)" : report.Creator)} | {(string.IsNullOrWhiteSpace(report.Producer) ? "(none)" : report.Producer)}");
        sb.AppendLine($"Created: {report.CreationDate}");
        sb.AppendLine($"XMP Metadata Stream: {(report.HasXmpMetadata ? "Present (will be removed)" : "None")}");
        sb.AppendLine($"Active Scripts / Triggers: {(report.HasActiveScriptsOrActions ? "Detected (blocked by Lunaris; will be stripped)" : "Clean (none detected)")}");
        sb.AppendLine($"Embedded Attachments: {(report.HasEmbeddedFiles ? "Present" : "None")}");
        sb.AppendLine($"Digital Signature Fields: {(report.SignatureFieldNames.Count == 0 ? "None" : string.Join(", ", report.SignatureFieldNames))}");

        MetadataSummaryText.Text = sb.ToString().TrimEnd();
    }

    private void Sanitize_Click(object sender, RoutedEventArgs e)
    {
        RequestedSanitize = true;
        DialogResult = true;
    }

    private void ArchivalExport_Click(object sender, RoutedEventArgs e)
    {
        RequestedArchivalExport = true;
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
