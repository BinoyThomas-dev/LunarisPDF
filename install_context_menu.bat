@echo off
setlocal
set "EXE_PATH=%~dp0dist\LunarisPDF-Portable\LunarisPDF.exe"
if not exist "%EXE_PATH%" set "EXE_PATH=%~dp0LunarisPDF.exe"
if not exist "%EXE_PATH%" (
    echo [ERROR] Could not find LunarisPDF.exe. Build or place this script next to LunarisPDF.exe.
    exit /b 1
)

set "BASE=HKCU\Software\Classes\SystemFileAssociations\.pdf\shell\LunarisPDF"
reg add "%BASE%" /v "MUIVerb" /d "Lunaris PDF Quick Actions" /f >nul
reg add "%BASE%" /v "Icon" /d "\"%EXE_PATH%\",0" /f >nul
reg add "%BASE%" /v "SubCommands" /d "" /f >nul

reg add "%BASE%\shell\01_Open" /ve /d "Open with Lunaris PDF" /f >nul
reg add "%BASE%\shell\01_Open" /v "Icon" /d "\"%EXE_PATH%\",0" /f >nul
reg add "%BASE%\shell\01_Open\command" /ve /d "\"%EXE_PATH%\" \"%%1\"" /f >nul

reg add "%BASE%\shell\02_Compress" /ve /d "Compress PDF (Lossless)" /f >nul
reg add "%BASE%\shell\02_Compress\command" /ve /d "\"%EXE_PATH%\" --compress \"%%1\"" /f >nul

reg add "%BASE%\shell\03_Ocr" /ve /d "Make Searchable PDF (Offline OCR)" /f >nul
reg add "%BASE%\shell\03_Ocr\command" /ve /d "\"%EXE_PATH%\" --ocr \"%%1\"" /f >nul

reg add "%BASE%\shell\04_Split" /ve /d "Split into Individual Pages" /f >nul
reg add "%BASE%\shell\04_Split\command" /ve /d "\"%EXE_PATH%\" --split \"%%1\"" /f >nul

reg add "%BASE%\shell\05_Markdown" /ve /d "Export to Markdown (.md)" /f >nul
reg add "%BASE%\shell\05_Markdown\command" /ve /d "\"%EXE_PATH%\" --to-markdown \"%%1\"" /f >nul

echo [OK] Added 'Lunaris PDF Quick Actions' submenu to Windows Explorer right-click menu.
endlocal
