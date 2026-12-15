<p align="center">
<img src="src/LunarisPDF/Assets/lunaris-logo.png" alt="Lunaris PDF Logo" width="128" />
</p>

<h1 align="center">Lunaris PDF</h1>

<p align="center">
<strong>Fast, private, 100% offline PDF reader, editor, form filler, and document toolkit for Windows.</strong><br/>
Free &amp; open-source (MIT License) — published by <strong>Blue Moon Foundation</strong>.
</p>

<p align="center">
<a href="https://apps.microsoft.com/detail/9N8MSSNG3BCF?hl=en-us&gl=IN&ocid=pdpshare">
<img src="https://img.shields.io/badge/Microsoft_Store-Download-1C3F80?style=for-the-badge&logo=microsoft&logoColor=white" alt="Download from Microsoft Store" />
</a>
<a href="https://github.com/BinoyThomas-dev/LunarisPDF/releases/latest">
<img src="https://img.shields.io/badge/Release-v1.7.0-0F244E?style=for-the-badge&logo=github&logoColor=white" alt="Latest Release v1.7.0" />
</a>
<img src="https://img.shields.io/badge/Platform-Windows_10%2F11_x64-1E3A6E?style=for-the-badge" alt="Windows 10/11 x64" />
<img src="https://img.shields.io/badge/License-MIT-2563EB?style=for-the-badge" alt="MIT License" />
</p>

## What's New in v1.7.0

* **Continuous Smooth Scroll & Direct Text Copy**: Scroll seamlessly through multi-page PDFs with `Ctrl + Mouse Wheel` zoom, background next-page pre-warming for instant page turns, and direct drag-to-select text copying (`Ctrl + C`).

* **Table of Contents & Personal Bookmarks**: Browse embedded document outlines in the new **Contents** sidebar tab, save personal local page bookmarks, and track live reading progress.

* **Offline Interactive PDF Form Filler (`AcroForm`)**: Fill text fields, checkboxes, and dropdowns locally without executing PDF JavaScript or XFA, with optional **Flatten & Save** to lock completed forms read-only.

* **Batch Processing Studio**: Process up to 100 PDFs in a single offline run—optimize file size, add watermarks, password-protect, merge files, or bulk-export to Word (`.docx`) and PNG images with magic-byte safety checks, cancellation support, and atomic saves.

* **Refreshed Sapphire & White `LP` Icon**: Clean monogram squircle icon across desktop shortcuts, Windows taskbar, Start Menu tiles (with full unplated MSIX targetsize support), and Microsoft Store assets.

See the full release history in [CHANGELOG.md](https://www.google.com/search?q=CHANGELOG.md).

## Core Features

### Reading & Navigation

* Modern Fluent Ribbon interface with live **Light & Dark Mode** switching across all windows and dialogs.

* **Clean Reader View** (`Ctrl + Shift + R` / `Esc`) with a floating minimal reader bar for distraction-free reading.

* Multi-document tabs, Two-Page Facing Spread, Fit Width / Fit Page, Full Screen (`F11`), and continuous smooth scrolling.

* Dedicated minimal `.pdf` document file icon and one-click Windows Default PDF App setup.

### Editing, Annotations & Forms

* Select and edit text directly on pages, add text annotations, highlight bands, sticky notes, watermarks, and page numbers.

* Fill interactive **AcroForm** PDFs offline and optionally flatten fields before saving.

* Built-in **Signature Pad** (draw or import a PNG signature) with local signature request tracking.

* Create standalone HTML Web Forms paired with matching PDF forms.

### Conversion, OCR & Page Organization

* **100% Offline Bidirectional Conversion**: Convert between PDF and **Word (`.docx`)**, **Excel (`.xlsx`)**, **PowerPoint (`.pptx`)**, and **PNG / JPG** images.

* **Offline OCR**: Extract editable text from scanned PDFs using Windows' built-in OCR engine.

* **Page Tools & Comparison**: Merge, split, extract, reorder, rotate, delete pages, optimize/compress PDFs (Lossless, 150 DPI Balanced, 96 DPI Compact), and **compare two PDFs side-by-side** with text diff.

* **Batch Processing Studio**: Run bulk optimization, watermarking, password protection, merging, or Word/PNG export across up to 100 PDFs locally.

### Privacy & Security by Design

* **100% Offline & Zero Telemetry**: Every document stays strictly on your PC—no accounts, no cloud uploads, no tracking.

* **Static Safe Rendering**: Zero PDF JavaScript or XFA execution; strict `%PDF-` magic-byte validation on input files.

* **True Permanent Redaction**: Burns black redaction bars directly into rasterized page pixels so sensitive data cannot be recovered.

* **Password Protection & Atomic Saves**: Encrypt PDFs with password protection, use private atomic temp writes, and enable optional local AutoSave recovery snapshots (1–15 minute intervals).

## Installation

### Option 1 — Microsoft Store (Recommended)

Install directly with automatic updates from the [Microsoft Store](https://apps.microsoft.com/detail/9N8MSSNG3BCF?hl=en-us&gl=IN&ocid=pdpshare).

### Option 2 — GitHub Releases (Installer or Portable)

Download the latest Windows x64 installer (`LunarisPDF-Setup-1.7.0-x64.exe`) or self-contained portable ZIP from [GitHub Releases](https://www.google.com/search?q=https%3A%2F%2Fgithub.com%2FBinoyThomas-dev%2FLunarisPDF%2Freleases%2Flatest).

## Useful Keyboard Shortcuts

| Shortcut | Action | 
| ----- | ----- | 
| `Ctrl + O` | Open PDF | 
| `Ctrl + S` | Save PDF | 
| `Ctrl + C` | Copy selected text directly from page | 
| `Ctrl + Wheel` | Smooth zoom in / out | 
| `Ctrl + Shift + R` | Toggle Clean Reader View (`Esc` to exit) | 
| `F11` | Toggle Full Screen | 

## Building from Source

**Requirements:** Windows 10/11 (x64) and [.NET 8 SDK](https://www.google.com/search?q=https%3A%2F%2Fdotnet.microsoft.com%2Fdownload%2Fdotnet%2F8.0).

```
git clone https://github.com/BinoyThomas-dev/LunarisPDF.git
cd LunarisPDF
dotnet publish src/LunarisPDF/LunarisPDF.csproj -c Release -r win-x64 --self-contained true -o dist/LunarisPDF-Portable

```

## Support the Project

Lunaris PDF is completely free and open-source with no subscriptions or paywalls. If it saves you time, you can support ongoing development here:

## Publisher & License

* **Publisher:** Blue Moon Foundation

* **Lead Developer:** Binoy Thomas ([@BinoyThomas-dev](https://www.google.com/search?q=https%3A%2F%2Fgithub.com%2FBinoyThomas-dev))

* **License:** [MIT License](https://www.google.com/search?q=LICENSE)