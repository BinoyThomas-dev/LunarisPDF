using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Windows;
using System.Windows.Controls;
using LunarisPDF.Services;

namespace LunarisPDF.Dialogs;

public partial class DigitalSignatureDialog : Window
{
    private readonly string _inputPdfPath;
    private readonly int _pageCount;
    private readonly PdfDigitalSignatureService _service = new();
    private List<CertificateChoice> _storeCerts = new();

    public string? SignedOutputPath { get; private set; }

    private sealed class VerifiedSignatureView
    {
        public string StatusSummary { get; init; } = "";
        public string SignerLine { get; init; } = "";
        public string DetailsLine { get; init; } = "";
    }

    public DigitalSignatureDialog(string inputPdfPath, int pageCount, int currentPageOneBased = 1)
    {
        InitializeComponent();
        _inputPdfPath = inputPdfPath;
        _pageCount = Math.Max(1, pageCount);
        StampPageBox.Text = Math.Clamp(currentPageOneBased, 1, _pageCount).ToString();

        LoadStoreCertificates();
        RunVerification();
    }

    private void LoadStoreCertificates()
    {
        _storeCerts = _service.ListPersonalStoreCertificates();
        StoreCertCombo.ItemsSource = _storeCerts;
        if (_storeCerts.Count > 0)
        {
            StoreCertCombo.SelectedIndex = 0;
            StatusText.Text = $"{_storeCerts.Count} signing certificate(s) found in Windows Certificate Store.";
        }
        else
        {
            StatusText.Text = "No personal certificates found in Windows Store. You can browse for a .pfx / .p12 file.";
        }
    }

    private void RunVerification()
    {
        var sigs = _service.VerifySignatures(_inputPdfPath);
        if (sigs.Count == 0)
        {
            VerifySummaryText.Text = "No cryptographic X.509 signatures found in this document.";
            SignaturesList.ItemsSource = Array.Empty<VerifiedSignatureView>();
            VerifyTab.Header = "Verify Signatures (0)";
            return;
        }

        int validCount = sigs.Count(s => s.IsIntegrityValid);
        VerifyTab.Header = $"Verify Signatures ({sigs.Count})";
        VerifySummaryText.Text = validCount == sigs.Count
            ? $"{sigs.Count} cryptographic signature(s) verified intact."
            : $"{validCount} of {sigs.Count} signature(s) intact \u2014 review warnings below.";

        SignaturesList.ItemsSource = sigs.Select(s => new VerifiedSignatureView
        {
            StatusSummary = $"#{s.Index}: {s.StatusSummary}",
            SignerLine = $"Signer: {s.SignerName}  |  Issuer: {s.IssuerName}",
            DetailsLine = $"Signed: {(s.SignedAtUtc.HasValue ? s.SignedAtUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm") : "Unknown")}" +
                          (string.IsNullOrWhiteSpace(s.Reason) ? "" : $"  |  Reason: {s.Reason}") +
                          (string.IsNullOrWhiteSpace(s.Location) ? "" : $"  |  Location: {s.Location}")
        }).ToList();
    }

    private void SourceRadio_Changed(object sender, RoutedEventArgs e)
    {
        if (StorePanel == null || PfxPanel == null) return;
        bool useStore = UseStoreRadio.IsChecked == true;
        StorePanel.Visibility = useStore ? Visibility.Visible : Visibility.Collapsed;
        PfxPanel.Visibility = useStore ? Visibility.Collapsed : Visibility.Visible;
    }

    private void RefreshStore_Click(object sender, RoutedEventArgs e)
    {
        LoadStoreCertificates();
    }

    private void BrowsePfx_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Select X.509 Certificate (.pfx / .p12)",
            Filter = "PKCS#12 Certificate (*.pfx;*.p12)|*.pfx;*.p12|All Files (*.*)|*.*"
        };
        if (dlg.ShowDialog(this) == true)
        {
            PfxPathBox.Text = dlg.FileName;
        }
    }

    private void Reverify_Click(object sender, RoutedEventArgs e)
    {
        RunVerification();
    }

    private void SignPdf_Click(object sender, RoutedEventArgs e)
    {
        X509Certificate2? cert = null;
        bool disposeCert = false;

        try
        {
            if (UseStoreRadio.IsChecked == true)
            {
                if (StoreCertCombo.SelectedItem is not CertificateChoice choice)
                {
                    System.Windows.MessageBox.Show(this,
                        "Select a certificate from the Windows Certificate Store, or switch to a .pfx / .p12 file.",
                        "Certificate Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                cert = choice.Certificate;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(PfxPathBox.Text) || !File.Exists(PfxPathBox.Text))
                {
                    System.Windows.MessageBox.Show(this,
                        "Choose a valid .pfx or .p12 certificate file first.",
                        "Certificate Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                cert = _service.LoadPfxCertificate(PfxPathBox.Text, PfxPasswordBox.Password);
                disposeCert = true;
            }

            if (!int.TryParse(StampPageBox.Text.Trim(), out int stampPage))
                stampPage = 1;
            stampPage = Math.Clamp(stampPage, 1, _pageCount);

            string corner = (StampCornerCombo.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "BottomRight";

            string baseName = Path.GetFileNameWithoutExtension(_inputPdfPath);
            string dir = Path.GetDirectoryName(_inputPdfPath) ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            var saveDlg = new Microsoft.Win32.SaveFileDialog
            {
                Title = "Save Digitally Signed PDF",
                InitialDirectory = dir,
                FileName = $"{baseName}_signed.pdf",
                Filter = "PDF Document (*.pdf)|*.pdf"
            };
            if (saveDlg.ShowDialog(this) != true) return;

            var opts = new DigitalSignOptions
            {
                Certificate = cert,
                Reason = ReasonBox.Text.Trim(),
                Location = LocationBox.Text.Trim(),
                ContactInfo = ContactBox.Text.Trim(),
                AddVisibleStamp = VisibleStampCheck.IsChecked == true,
                StampPageNumberOneBased = stampPage,
                StampCorner = corner
            };

            _service.SignPdf(_inputPdfPath, saveDlg.FileName, opts);
            SignedOutputPath = saveDlg.FileName;
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(this,
                $"Could not digitally sign the PDF:\n{ex.Message}",
                "Digital Signature Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            if (disposeCert) cert?.Dispose();
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
