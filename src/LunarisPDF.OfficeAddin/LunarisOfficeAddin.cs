using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace LunarisPDF.OfficeAddin;

/// <summary>
/// 100% offline Microsoft Word, Excel, and PowerPoint COM Ribbon Add-in for Lunaris PDF.
/// Adds a native "Lunaris PDF" tab to the Office Ribbon with one-click PDF export,
/// lossless compression, metadata privacy scrubbing, and direct launch into Lunaris PDF.
/// </summary>
[ComVisible(true)]
[Guid("8A6E4D12-5F2B-4E91-9C3A-7D1F8B4E2091")]
[ProgId("LunarisPDF.OfficeAddin")]
[ClassInterface(ClassInterfaceType.AutoDual)]
public sealed class LunarisOfficeAddin : IDTExtensibility2, IRibbonExtensibility
{
    private dynamic? _hostApp;

    public void OnConnection(object application, ExtConnectMode connectMode, object addInInst, ref Array custom)
    {
        _hostApp = application;
    }

    public void OnDisconnection(ExtDisconnectMode removeMode, ref Array custom)
    {
        _hostApp = null;
    }

    public void OnAddInsUpdate(ref Array custom) { }
    public void OnStartupComplete(ref Array custom) { }
    public void OnBeginShutdown(ref Array custom) { }

    public string GetCustomUI(string ribbonId)
    {
        return """
               <customUI xmlns="http://schemas.microsoft.com/office/2009/07/customui">
                 <ribbon>
                   <tabs>
                     <tab id="LunarisPdfTab" label="Lunaris PDF">
                       <group id="LunarisCreateGroup" label="Create PDF (Offline)">
                         <button id="BtnLunarisCreateOpen"
                                 label="Create PDF &amp; Open"
                                 size="large"
                                 imageMso="FileSaveAsPdfOrXps"
                                 screentip="Create PDF &amp; Open in Lunaris PDF"
                                 supertip="Exports the active document using native Office formatting and opens it directly in Lunaris PDF."
                                 onAction="OnCreatePdfOpen" />
                         <button id="BtnLunarisCreateCompress"
                                 label="Create &amp; Compress"
                                 size="large"
                                 imageMso="PictureCompress"
                                 screentip="Create &amp; Compress PDF"
                                 supertip="Exports the active document to PDF and runs Lunaris PDF lossless compression offline."
                                 onAction="OnCreatePdfCompress" />
                         <button id="BtnLunarisCreateScrub"
                                 label="Create &amp; Privacy Scrub"
                                 size="large"
                                 imageMso="DocumentInspector"
                                 screentip="Create &amp; Scrub Metadata"
                                 supertip="Exports the active document to PDF and strips hidden author and revision metadata offline."
                                 onAction="OnCreatePdfScrub" />
                       </group>
                       <group id="LunarisAppGroup" label="Lunaris Studio">
                         <button id="BtnLunarisOpenApp"
                                 label="Open Lunaris PDF"
                                 size="large"
                                 imageMso="FileOpen"
                                 screentip="Launch Lunaris PDF"
                                 supertip="Open the Lunaris PDF offline desktop toolkit."
                                 onAction="OnOpenLunaris" />
                       </group>
                     </tab>
                   </tabs>
                 </ribbon>
               </customUI>
               """;
    }

    public void OnCreatePdfOpen(IRibbonControl control) => ExportActiveDocumentAndLaunch(null);
    public void OnCreatePdfCompress(IRibbonControl control) => ExportActiveDocumentAndLaunch("--compress");
    public void OnCreatePdfScrub(IRibbonControl control) => ExportActiveDocumentAndLaunch("--privacy-scrub");

    public void OnOpenLunaris(IRibbonControl control)
    {
        string? exe = ResolveLunarisExePath();
        if (exe == null)
        {
            ShowError("Could not locate LunarisPDF.exe next to the Office add-in.");
            return;
        }
        LaunchProcess(exe, string.Empty);
    }

    private void ExportActiveDocumentAndLaunch(string? cliFlag)
    {
        if (_hostApp == null) return;

        string? exe = ResolveLunarisExePath();
        if (exe == null)
        {
            ShowError("Could not locate LunarisPDF.exe. Re-connect MS Office from Lunaris PDF Preferences.");
            return;
        }

        try
        {
            string appName = ((string)_hostApp.Name) ?? string.Empty;
            string? outputPdf = null;

            if (appName.Contains("Word", StringComparison.OrdinalIgnoreCase))
            {
                dynamic doc = _hostApp.ActiveDocument;
                outputPdf = BuildTargetPdfPath((string)doc.FullName, (string)doc.Name);
                // 17 = wdExportFormatPDF
                doc.ExportAsFixedFormat(outputPdf, 17, false);
            }
            else if (appName.Contains("Excel", StringComparison.OrdinalIgnoreCase))
            {
                dynamic wb = _hostApp.ActiveWorkbook;
                outputPdf = BuildTargetPdfPath((string)wb.FullName, (string)wb.Name);
                // 0 = xlTypePDF
                wb.ExportAsFixedFormat(0, outputPdf);
            }
            else if (appName.Contains("PowerPoint", StringComparison.OrdinalIgnoreCase))
            {
                dynamic pres = _hostApp.ActivePresentation;
                outputPdf = BuildTargetPdfPath((string)pres.FullName, (string)pres.Name);
                // 2 = ppFixedFormatTypePDF
                pres.ExportAsFixedFormat(outputPdf, 2);
            }
            else
            {
                ShowError($"Unsupported Office host: {appName}");
                return;
            }

            if (string.IsNullOrWhiteSpace(outputPdf) || !File.Exists(outputPdf))
            {
                ShowError("Could not export the active document to PDF. Make sure a document is open.");
                return;
            }

            string args = string.IsNullOrWhiteSpace(cliFlag)
                ? $"\"{outputPdf}\""
                : $"{cliFlag} \"{outputPdf}\"";
            LaunchProcess(exe, args);
        }
        catch (Exception ex)
        {
            ShowError($"Lunaris PDF export failed:\n{ex.Message}");
        }
    }

    private static string BuildTargetPdfPath(string? fullPath, string? docName)
    {
        string safeStem = Path.GetFileNameWithoutExtension(string.IsNullOrWhiteSpace(docName) ? "Document" : docName);
        foreach (char c in Path.GetInvalidFileNameChars())
            safeStem = safeStem.Replace(c, '_');

        string folder = !string.IsNullOrWhiteSpace(fullPath) && Path.IsPathRooted(fullPath) && Directory.Exists(Path.GetDirectoryName(fullPath))
            ? Path.GetDirectoryName(fullPath)!
            : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        Directory.CreateDirectory(folder);
        return Path.Combine(folder, $"{safeStem}.pdf");
    }

    private static string? ResolveLunarisExePath()
    {
        string addinDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? AppContext.BaseDirectory;
        string beside = Path.Combine(addinDir, "LunarisPDF.exe");
        if (File.Exists(beside)) return beside;

        string parentExe = Path.GetFullPath(Path.Combine(addinDir, "..", "LunarisPDF.exe"));
        if (File.Exists(parentExe)) return parentExe;

        return null;
    }

    private static void LaunchProcess(string exePath, string arguments)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = exePath,
            Arguments = arguments,
            UseShellExecute = true
        });
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

    private static void ShowError(string message) =>
        MessageBoxW(IntPtr.Zero, message, "Lunaris PDF for Microsoft Office", 0x00000030);
}
