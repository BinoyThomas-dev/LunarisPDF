<p align="center">
  <img src="src/LunarisPDF/Assets/lunaris-logo.png" alt="Lunaris PDF Logo" width="128" />
</p>

<h1 align="center">Lunaris PDF</h1>

<p align="center">
  <strong>Fast, private, 100% offline PDF reader, editor, form filler, markup studio, and document toolkit for Windows.</strong><br/>
  Free &amp; open-source (MIT License) — published by <strong>Blue Moon Foundation</strong>.
</p>

<p align="center">
  <a href="https://apps.microsoft.com/detail/9N8MSSNG3BCF?hl=en-us&gl=IN&ocid=pdpshare">
    <img src="https://img.shields.io/badge/Microsoft_Store-Download-1C3F80?style=for-the-badge&logo=microsoft&logoColor=white" alt="Download from Microsoft Store" />
  </a>
  <a href="https://github.com/BinoyThomas-dev/LunarisPDF/releases/latest">
    <img src="https://img.shields.io/badge/Release-v1.9.0-0F244E?style=for-the-badge&logo=github&logoColor=white" alt="Latest Release v1.9.0" />
  </a>
  <img src="https://img.shields.io/badge/Platform-Windows_10%2F11_x64-1E3A6E?style=for-the-badge" alt="Windows 10/11 x64" />
  <img src="https://img.shields.io/badge/License-MIT-2563EB?style=for-the-badge" alt="MIT License" />
</p>

---

## What's New in v1.9.0 (Power-User Edition)

- **True Searchable OCR Text Layer**: Turn scanned PDFs into `Ctrl+F` searchable, copy-selectable documents offline without altering a single pixel of the original scan, with Windows OCR language selection.
- **Visual Drag-and-Drop Page Organizer**: Reorder pages visually in a live thumbnail grid, multi-select for bulk rotate/delete, or **Ctrl+Drag** thumbnails straight onto your Desktop or File Explorer to extract them as a new PDF.
- **Whiteout, Rubber Stamps & Image Insert**: Erase dark scan edges with opaque Whiteout boxes, stamp pages with dated vector stamps (`APPROVED`, `CONFIDENTIAL`, `DRAFT`, `PAID`, `VOID`), or place PNG/JPG images directly on pages.
- **Annotation Summary Export & Roman Page Labels**: Export all review notes and highlights to Markdown (`.md`) or CSV (`.csv`), and set Roman front-matter / Arabic body page labels (`i, ii, iii` -> `1, 2, 3`).
- **Microsoft Office Ribbon Add-in (Word, Excel & PowerPoint)**: Adds a native **Lunaris PDF** tab directly inside Word, Excel, and PowerPoint for one-click *Create PDF & Open*, *Create & Compress*, and *Create & Privacy Scrub* — 100% offline, zero admin rights required (enable during setup or anytime in **Preferences**).
- **Windows Explorer Quick Actions & CLI**: Right-click any `.pdf` in File Explorer to Compress, Run Searchable OCR, Split Pages, or Export to Markdown — or automate with `--compress`, `--ocr`, `--split`, `--merge`, and `--to-markdown`.

## What's New in v1.8.0 (Phase 2 Pro Toolkit)

- **Draw & Markup Studio**: Draw crisp vector freehand ink, arrows, callout rectangles, highlight bars, underlines, and strikethroughs directly over PDF pages with color/width controls, stroke undo, and `Ctrl + Z` backup recovery.
- **Privacy Sanitizer & Archival Export**: Inspect hidden metadata, XMP streams, active script triggers, and signature fields offline—scrub identifying metadata in one click or export a flat, zero-metadata archival PDF.
- **Headers, Footers, Bates Numbering & Margin Crop**: Stamp dynamic headers/footers (`{page}`, `{total}`, `{date}`, `{file}`) and sequential Bates numbers for legal/office documents, or trim white margins non-destructively.
- **Offline Read Aloud (Text-to-Speech) & Smart Split**: Listen to any PDF page offline via built-in Windows speech voices (`0.7x`–`1.8x` speed), and split large PDFs automatically by Table of Contents bookmarks, every N pages, or single pages.
- **PDF to Markdown (`.md`) & Booklet / N-Up Print Layout**: Export structured Markdown with auto-detected headings and bullets, or impose vector 2-Up Landscape, 4-Up Grid, and Saddle-Stitch Booklet PDFs for double-sided printing.

See the full release history in [CHANGELOG.md](CHANGELOG.md).

---

## Core Features

### Reading & Accessibility
- Modern Fluent Ribbon interface with live **Light & Dark Mode** switching across all windows and dialogs.
- **Continuous Smooth Scroll**, `Ctrl + Mouse Wheel` zoom, background next-page pre-warming, and direct drag-to-copy text (`Ctrl + C`).
- **Clean Reader View** (`Ctrl + Shift + R` / `Esc`), **Offline Read Aloud (TTS)**, multi-document tabs, Two-Page Facing Spread, **Contents (Table of Contents) & Personal Bookmarks** sidebar, and live reading progress.
- Dedicated minimal `.pdf` document file icon and one-click Windows Default PDF App setup.

### Editing, Markup, Forms & Signatures
- **Draw & Markup Studio** (vector pen, arrows, rectangles, highlights, underlines, strikethroughs), plus Select & Edit Text, typewriter annotations, sticky notes, watermarks, headers/footers, and Bates numbering.
- **Offline Interactive PDF Form Filler (`AcroForm`)** with optional **Flatten & Save** (zero PDF JavaScript or XFA execution).
- Built-in **Signature Pad** (draw or import a PNG signature) with local signature request tracking, plus standalone HTML + PDF Web Form builder.

### Conversion, OCR, Organization & Batch Studio
- **100% Offline Bidirectional Conversion**: Convert between PDF and **Word (`.docx`)**, **Excel (`.xlsx`)**, **PowerPoint (`.pptx`)**, **Markdown (`.md`)**, and **PNG / JPG** images.
- **Offline OCR**: Extract editable text from scanned PDFs using Windows' built-in OCR engine.
- **Page Tools, Smart Split & Booklet Layout**: Merge, split by bookmarks or N pages, reorder, rotate, delete, crop margins, optimize/compress (Lossless / 150 DPI / 96 DPI), impose 2-Up/4-Up/Booklet layouts, and **compare two PDFs side-by-side**.
- **Batch Processing Studio**: Optimize, watermark, password-protect, merge, or export up to 100 PDFs at once offline.

### Privacy & Security by Design
- **100% Offline & Zero Telemetry**: Every document stays strictly on your PC—no accounts, no cloud uploads, no tracking.
- **Static Safe Rendering & Privacy Sanitizer**: Zero PDF JavaScript or XFA execution, `%PDF-` magic-byte checks, one-click metadata scrubbing, and flat archival PDF export.
- **True Permanent Redaction & Encryption**: Rasterized permanent redaction, password encryption, atomic temp writes, and optional local AutoSave recovery snapshots (1–15 min).

---

## Installation

### Option 1 — Microsoft Store (Recommended)
Install directly with automatic updates from the [Microsoft Store](https://apps.microsoft.com/detail/9N8MSSNG3BCF?hl=en-us&gl=IN&ocid=pdpshare).

### Option 2 — GitHub Releases (Installer or Portable)
Download the latest Windows x64 installer (`LunarisPDF-Setup-1.9.0-x64.exe`) or self-contained portable ZIP from [GitHub Releases](https://github.com/BinoyThomas-dev/LunarisPDF/releases/latest).

---

## Building from Source

**Requirements:** Windows 10/11 (x64) and [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/BinoyThomas-dev/LunarisPDF.git
cd LunarisPDF
dotnet publish src/LunarisPDF/LunarisPDF.csproj -c Release -r win-x64 --self-contained true -o dist/LunarisPDF-Portable
```

---

## Support the Project

Lunaris PDF is completely free and open-source with no subscriptions or paywalls. If it saves you time, you can support ongoing development here:

[![Buy Me a Coffee](https://img.shields.io/badge/Buy_Me_a_Coffee-Support_Development-FFDD00?style=for-the-badge&logo=buy-me-a-coffee&logoColor=black)](https://buymeacoffee.com/binoythomas)

---

## Publisher & License

- **Publisher:** Blue Moon Foundation
- **Lead Developer:** Binoy Thomas ([@BinoyThomas-dev](https://github.com/BinoyThomas-dev))
- **License:** [MIT License](LICENSE)
