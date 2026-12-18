using System.IO;
using Microsoft.Win32;

namespace LunarisPDF.Services;

/// <summary>
/// Registers or unregisters the Lunaris PDF COM Ribbon Add-in per-user (HKCU) for
/// Microsoft Word, Excel, and PowerPoint with zero administrator privileges required.
/// </summary>
public static class OfficeAddinRegistrationService
{
    public const string ProgId = "LunarisPDF.OfficeAddin";
    public const string Clsid = "{8A6E4D12-5F2B-4E91-9C3A-7D1F8B4E2091}";
    private static readonly string[] OfficeHosts = { "Word", "Excel", "PowerPoint" };

    public static string? FindComHostDllPath()
    {
        string baseDir = AppContext.BaseDirectory;
        string direct = Path.Combine(baseDir, "LunarisPDF.OfficeAddin.comhost.dll");
        if (File.Exists(direct)) return direct;

        string sub = Path.Combine(baseDir, "OfficeAddin", "LunarisPDF.OfficeAddin.comhost.dll");
        if (File.Exists(sub)) return sub;

        return null;
    }

    public static bool IsRegistered()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey($@"Software\Microsoft\Office\Word\Addins\{ProgId}");
            return key != null;
        }
        catch
        {
            return false;
        }
    }

    public static (bool Success, string Message) RegisterCurrentUser()
    {
        string? comHost = FindComHostDllPath();
        if (string.IsNullOrWhiteSpace(comHost) || !File.Exists(comHost))
        {
            return (false, "Office add-in library (LunarisPDF.OfficeAddin.comhost.dll) was not found in the installation folder.");
        }

        try
        {
            // 1. Register COM CLSID & ProgID under HKCU (no UAC / admin required)
            using (var progKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ProgId}"))
            {
                progKey.SetValue(string.Empty, "Lunaris PDF Office Ribbon Add-in");
                using var clsidRef = progKey.CreateSubKey("CLSID");
                clsidRef.SetValue(string.Empty, Clsid);
            }

            using (var clsidKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\CLSID\{Clsid}"))
            {
                clsidKey.SetValue(string.Empty, "Lunaris PDF Office Ribbon Add-in");
                using (var inproc = clsidKey.CreateSubKey("InprocServer32"))
                {
                    inproc.SetValue(string.Empty, comHost);
                    inproc.SetValue("ThreadingModel", "Both");
                }
                using (var progRef = clsidKey.CreateSubKey("ProgID"))
                {
                    progRef.SetValue(string.Empty, ProgId);
                }
            }

            // 2. Register Ribbon Add-in for Word, Excel, and PowerPoint
            foreach (var host in OfficeHosts)
            {
                using var addinKey = Registry.CurrentUser.CreateSubKey($@"Software\Microsoft\Office\{host}\Addins\{ProgId}");
                addinKey.SetValue("FriendlyName", "Lunaris PDF");
                addinKey.SetValue("Description", "100% Offline PDF Creation, Compression & Privacy Scrubbing by Blue Moon Foundation");
                addinKey.SetValue("LoadBehavior", 3, RegistryValueKind.DWord);
                addinKey.SetValue("CommandLineSafe", 0, RegistryValueKind.DWord);
            }

            return (true, "Connected! Restart Microsoft Word, Excel, or PowerPoint to see the new 'Lunaris PDF' ribbon tab.");
        }
        catch (Exception ex)
        {
            return (false, $"Could not register Office add-in: {ex.Message}");
        }
    }

    public static (bool Success, string Message) UnregisterCurrentUser()
    {
        try
        {
            foreach (var host in OfficeHosts)
                Registry.CurrentUser.DeleteSubKeyTree($@"Software\Microsoft\Office\{host}\Addins\{ProgId}", throwOnMissingSubKey: false);

            Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\{ProgId}", throwOnMissingSubKey: false);
            Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\CLSID\{Clsid}", throwOnMissingSubKey: false);

            return (true, "Disconnected Lunaris PDF from Microsoft Word, Excel, and PowerPoint.");
        }
        catch (Exception ex)
        {
            return (false, $"Could not disconnect Office add-in: {ex.Message}");
        }
    }
}
