#define MyAppName "Lunaris PDF"
#ifndef MyAppVersion
  #define MyAppVersion "1.9.0"
#endif
#define MyAppPublisher "Blue Moon Foundation"
#define MyAppURL "https://github.com/BinoyThomas-dev/LunarisPDF"
#define MyAppExeName "LunarisPDF.exe"

[Setup]
AppId={{7B4E2D90-9A11-4F2A-8C31-0E8B5F112C44}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}/issues
AppUpdatesURL={#MyAppURL}/releases
DefaultDirName={autopf}\LunarisPDF
DefaultGroupName={#MyAppName}
PrivilegesRequiredOverridesAllowed=dialog
SetupIconFile=..\src\LunarisPDF\Assets\lunaris.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
OutputDir=..\dist\installer
OutputBaseFilename=LunarisPDF-Setup-{#MyAppVersion}-x64
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
ChangesAssociations=yes

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional icons:"
Name: "associatepdf"; Description: "Register Lunaris PDF for .pdf files"; GroupDescription: "File associations:"
Name: "contextmenu"; Description: "Add 'Lunaris PDF Quick Actions' to Windows Explorer right-click menu"; GroupDescription: "File associations:"
Name: "officeaddin"; Description: "Add 'Lunaris PDF' ribbon tab to Microsoft Word, Excel & PowerPoint"; GroupDescription: "Microsoft Office integration:"

[Files]
Source: "..\dist\LunarisPDF-Portable\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Registry]
Root: HKA; Subkey: "Software\Classes\.pdf\OpenWithProgids"; ValueType: string; ValueName: "LunarisPDF.Document"; ValueData: ""; Flags: uninsdeletevalue; Tasks: associatepdf
Root: HKA; Subkey: "Software\Classes\LunarisPDF.Document"; ValueType: string; ValueName: ""; ValueData: "PDF Document (Lunaris PDF)"; Flags: uninsdeletekey; Tasks: associatepdf
Root: HKA; Subkey: "Software\Classes\LunarisPDF.Document\DefaultIcon"; ValueType: string; ValueName: ""; ValueData: """{app}\Assets\lunaris-pdf-doc.ico"",0"; Flags: uninsdeletekey; Tasks: associatepdf
Root: HKA; Subkey: "Software\Classes\LunarisPDF.Document\shell\open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"" ""%1"""; Flags: uninsdeletekey; Tasks: associatepdf
Root: HKA; Subkey: "Software\LunarisPDF\Capabilities"; ValueType: string; ValueName: "ApplicationName"; ValueData: "Lunaris PDF"; Flags: uninsdeletekey; Tasks: associatepdf
Root: HKA; Subkey: "Software\LunarisPDF\Capabilities"; ValueType: string; ValueName: "ApplicationDescription"; ValueData: "Free, 100% Offline PDF Reader, Converter & Studio"; Flags: uninsdeletekey; Tasks: associatepdf
Root: HKA; Subkey: "Software\LunarisPDF\Capabilities\FileAssociations"; ValueType: string; ValueName: ".pdf"; ValueData: "LunarisPDF.Document"; Flags: uninsdeletekey; Tasks: associatepdf
Root: HKA; Subkey: "Software\RegisteredApplications"; ValueType: string; ValueName: "LunarisPDF"; ValueData: "Software\LunarisPDF\Capabilities"; Flags: uninsdeletevalue; Tasks: associatepdf

; Windows Explorer Quick Actions cascading context menu for .pdf files
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\LunarisPDF"; ValueType: string; ValueName: "MUIVerb"; ValueData: "Lunaris PDF Quick Actions"; Flags: uninsdeletekey; Tasks: contextmenu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\LunarisPDF"; ValueType: string; ValueName: "Icon"; ValueData: """{app}\{#MyAppExeName}"",0"; Tasks: contextmenu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\LunarisPDF"; ValueType: string; ValueName: "SubCommands"; ValueData: ""; Tasks: contextmenu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\LunarisPDF\shell\01_Open"; ValueType: string; ValueName: ""; ValueData: "Open with Lunaris PDF"; Tasks: contextmenu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\LunarisPDF\shell\01_Open\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"" ""%1"""; Tasks: contextmenu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\LunarisPDF\shell\02_Compress"; ValueType: string; ValueName: ""; ValueData: "Compress PDF (Lossless)"; Tasks: contextmenu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\LunarisPDF\shell\02_Compress\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"" --compress ""%1"""; Tasks: contextmenu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\LunarisPDF\shell\03_Ocr"; ValueType: string; ValueName: ""; ValueData: "Make Searchable PDF (Offline OCR)"; Tasks: contextmenu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\LunarisPDF\shell\03_Ocr\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"" --ocr ""%1"""; Tasks: contextmenu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\LunarisPDF\shell\04_Split"; ValueType: string; ValueName: ""; ValueData: "Split into Individual Pages"; Tasks: contextmenu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\LunarisPDF\shell\04_Split\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"" --split ""%1"""; Tasks: contextmenu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\LunarisPDF\shell\05_Markdown"; ValueType: string; ValueName: ""; ValueData: "Export to Markdown (.md)"; Tasks: contextmenu
Root: HKA; Subkey: "Software\Classes\SystemFileAssociations\.pdf\shell\LunarisPDF\shell\05_Markdown\command"; ValueType: string; ValueName: ""; ValueData: """{app}\{#MyAppExeName}"" --to-markdown ""%1"""; Tasks: contextmenu

; Microsoft Word, Excel & PowerPoint COM Ribbon Add-in (Per-User HKCU, zero admin required)
Root: HKCU; Subkey: "Software\Classes\LunarisPDF.OfficeAddin"; ValueType: string; ValueName: ""; ValueData: "Lunaris PDF Office Ribbon Add-in"; Flags: uninsdeletekey; Tasks: officeaddin
Root: HKCU; Subkey: "Software\Classes\LunarisPDF.OfficeAddin\CLSID"; ValueType: string; ValueName: ""; ValueData: "{{8A6E4D12-5F2B-4E91-9C3A-7D1F8B4E2091}"; Tasks: officeaddin
Root: HKCU; Subkey: "Software\Classes\CLSID\{{8A6E4D12-5F2B-4E91-9C3A-7D1F8B4E2091}"; ValueType: string; ValueName: ""; ValueData: "Lunaris PDF Office Ribbon Add-in"; Flags: uninsdeletekey; Tasks: officeaddin
Root: HKCU; Subkey: "Software\Classes\CLSID\{{8A6E4D12-5F2B-4E91-9C3A-7D1F8B4E2091}\InprocServer32"; ValueType: string; ValueName: ""; ValueData: "{app}\LunarisPDF.OfficeAddin.comhost.dll"; Tasks: officeaddin
Root: HKCU; Subkey: "Software\Classes\CLSID\{{8A6E4D12-5F2B-4E91-9C3A-7D1F8B4E2091}\InprocServer32"; ValueType: string; ValueName: "ThreadingModel"; ValueData: "Both"; Tasks: officeaddin
Root: HKCU; Subkey: "Software\Classes\CLSID\{{8A6E4D12-5F2B-4E91-9C3A-7D1F8B4E2091}\ProgID"; ValueType: string; ValueName: ""; ValueData: "LunarisPDF.OfficeAddin"; Tasks: officeaddin
Root: HKCU; Subkey: "Software\Microsoft\Office\Word\Addins\LunarisPDF.OfficeAddin"; ValueType: string; ValueName: "FriendlyName"; ValueData: "Lunaris PDF"; Flags: uninsdeletekey; Tasks: officeaddin
Root: HKCU; Subkey: "Software\Microsoft\Office\Word\Addins\LunarisPDF.OfficeAddin"; ValueType: string; ValueName: "Description"; ValueData: "100% Offline PDF Creation, Compression & Privacy Scrubbing"; Tasks: officeaddin
Root: HKCU; Subkey: "Software\Microsoft\Office\Word\Addins\LunarisPDF.OfficeAddin"; ValueType: dword; ValueName: "LoadBehavior"; ValueData: "3"; Tasks: officeaddin
Root: HKCU; Subkey: "Software\Microsoft\Office\Excel\Addins\LunarisPDF.OfficeAddin"; ValueType: string; ValueName: "FriendlyName"; ValueData: "Lunaris PDF"; Flags: uninsdeletekey; Tasks: officeaddin
Root: HKCU; Subkey: "Software\Microsoft\Office\Excel\Addins\LunarisPDF.OfficeAddin"; ValueType: string; ValueName: "Description"; ValueData: "100% Offline PDF Creation, Compression & Privacy Scrubbing"; Tasks: officeaddin
Root: HKCU; Subkey: "Software\Microsoft\Office\Excel\Addins\LunarisPDF.OfficeAddin"; ValueType: dword; ValueName: "LoadBehavior"; ValueData: "3"; Tasks: officeaddin
Root: HKCU; Subkey: "Software\Microsoft\Office\PowerPoint\Addins\LunarisPDF.OfficeAddin"; ValueType: string; ValueName: "FriendlyName"; ValueData: "Lunaris PDF"; Flags: uninsdeletekey; Tasks: officeaddin
Root: HKCU; Subkey: "Software\Microsoft\Office\PowerPoint\Addins\LunarisPDF.OfficeAddin"; ValueType: string; ValueName: "Description"; ValueData: "100% Offline PDF Creation, Compression & Privacy Scrubbing"; Tasks: officeaddin
Root: HKCU; Subkey: "Software\Microsoft\Office\PowerPoint\Addins\LunarisPDF.OfficeAddin"; ValueType: dword; ValueName: "LoadBehavior"; ValueData: "3"; Tasks: officeaddin

[Run]
Filename: "ms-settings:defaultapps"; Description: "Allow Lunaris PDF to be your default PDF application? (Opens Windows Default Apps)"; Flags: shellexec nowait postinstall skipifsilent
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; Flags: nowait postinstall skipifsilent
