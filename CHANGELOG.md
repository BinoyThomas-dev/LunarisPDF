# Changelog — Lunaris PDF

All notable changes to **Lunaris PDF** (Blue Moon Foundation / Binoy Thomas) are documented here.

## [1.9.0] — 2026-12-18 (Power-User Edition)

### Added
- **True Searchable OCR Text Layer (Offline)**: Embeds word-aligned invisible text directly over scanned PDF pages using Windows OCR (`OcrOptionsDialog` + `PdfOcrService`) so original scan visuals remain 100% intact while unlocking `Ctrl+F` search and drag-copy, with language pack selection and optional `.txt` sidecar.
- **Visual Drag-and-Drop Page Organizer & Explorer Drag-Out**: Upgraded `OrganizePagesDialog` into a live async thumbnail grid with multi-select rotate/duplicate/delete, drag-and-drop page reordering, and `Ctrl+Drag` directly onto Windows Explorer or Desktop to extract selected pages as a new PDF.
- **Whiteout, Dated Rubber Stamps & Local Image Insertion**: Extended Draw & Markup Studio with opaque Whiteout boxes for cleaning scan borders, tilted double-bordered vector stamps (`APPROVED`, `CONFIDENTIAL`, `DRAFT`, `PAID`, `REVIEWED`, `VOID` or custom text with optional date), and local PNG/JPG image placement.
- **Annotation Summary Export & ISO 32000 Roman Page Labels**: Export all highlights, sticky notes, and comments to structured Markdown (`.md`) or CSV (`.csv`) via `PdfAnnotationExportService`, and assign Roman/Arabic/prefix section page labels (`i, ii, iii` -> `1, 2, 3`) via `HeaderBatesCropDialog`.
- **Microsoft Office Ribbon Add-in (`LunarisPDF.OfficeAddin`)**: Native `.NET 8` COM Ribbon Add-in for Microsoft Word, Excel, and PowerPoint adding a `Lunaris PDF` tab (*Create PDF & Open*, *Create & Compress*, *Create & Privacy Scrub*, *Open Lunaris PDF*) with zero-admin per-user registration via Inno Setup or **Preferences -> Connect to MS Office**.
- **Windows Explorer Right-Click Quick Actions & Headless CLI**: Added `CliCommandService` (`--compress`, `--ocr`, `--split`, `--merge`, `--to-markdown`, `--export-annotations`, `--silent`) and a cascading `Lunaris PDF Quick Actions` Windows Explorer context submenu in both `install_context_menu.bat` and `installer/LunarisPDF.iss`.

## [1.8.0] — 2026-12-18 (Phase 2 Pro Toolkit)
### Added
- **Draw & Markup Studio (`PdfMarkupService` / `MarkupStudioDialog`):** Draw crisp vector freehand pen ink, arrows, rectangles, highlights, underlines, and strikethroughs directly over rendered PDF pages with custom colors, stroke widths, stroke undo, and in-place `Ctrl+Z` backup support.
- **Privacy Sanitizer & Archival Export (`PdfPrivacyService` / `PrivacySanitizerDialog`):** Inspect hidden document metadata, XMP streams, active script/action dictionaries, and digital signature fields offline; scrub identifying metadata and scripts in one click or export a flat, static archival PDF.
- **Headers, Footers, Bates Numbering & Margin Crop (`PdfLayoutService` / `HeaderBatesCropDialog`):** Add dynamic headers/footers (`{page}`, `{total}`, `{date}`, `{file}`), sequential Bates numbering with custom prefixes/digits/corners, and non-destructive `CropBox` margin trimming across all pages or custom ranges.
- **Offline Read Aloud (Text-to-Speech) (`PdfSpeechService` / `ReadAloudDialog`):** Listen to PDF pages 100% offline via Windows built-in speech synthesis with installed voice selection, `0.7x`–`1.8x` speed control, pause/resume, and automatic temp audio cleanup.
- **Smart Split PDF (`PdfSmartSplitService` / `SmartSplitDialog`):** Automatically split large PDFs by top-level Table of Contents bookmarks (named after each chapter), by fixed N-page chunks, or into individual single-page PDFs without altering the original file.
- **PDF to Markdown (`.md`) & Booklet / N-Up Print Layout (`PdfMarkdownAndBookletService` / `BookletLayoutDialog`):** Export structured Markdown with typography-inferred headings and bullet lists, and generate vector 2-Up Landscape, 4-Up Grid, or Saddle-Stitch Booklet PDFs with zero quality loss.

## [1.7.0] — 2026-12-14
### Added
- **Continuous Smooth Scroll & `Ctrl+Wheel` Zoom:** Seamlessly scroll across pages without manual clicking, zoom smoothly with `Ctrl + Mouse Wheel`, and benefit from background next-page LRU pre-warming for instant low-RAM page transitions.
- **Direct Text Selection & Instant Copy (`Ctrl+C`):** Drag directly over text on any PDF page in normal reading mode to highlight, copy (`Ctrl+C`), or jump straight into editing without switching tools.
- **Bookmarks / Table of Contents (`Outline`) Sidebar Tab:** Added a **Contents** tab alongside `Pages` and `Search` that extracts hierarchical PDF outlines offline via `PdfPig`, supports personal local page bookmarks, and shows a live reading progress indicator.
- **Interactive PDF Form Filler (`AcroForm`) + Flatten & Save:** Fill text boxes, checkboxes, and dropdowns inside interactive PDF forms 100% locally (with zero PDF JavaScript execution) and optionally flatten into a read-only copy.
- **Batch Processing Studio:** Optimize, watermark, password-protect, merge, or export up to 100 PDFs at once into a separate output folder with live progress, cancellation, and per-file magic-byte validation.
- **Refreshed Sapphire & White `LP` Icon:** Replaced app, installer, and MSIX Store/unplated taskbar icons with the clean Sapphire & White `LP` monogram.

### Security & Performance
- Recursive outline depth and node-count caps prevent malformed or cyclic PDF outlines from crashing or freezing the reader.
- All AcroForm filling runs strictly without PDF JavaScript or XFA execution and writes atomically with `Ctrl+Z` undo backups.

## [1.6.0] — 2026-12-11
- Added Clean Reader View (`Ctrl+Shift+R` / `Esc`) with floating page, tint, and zoom controls.
- Added dedicated transparent PDF document file icon (`lunaris-pdf-doc.ico` / `PdfDocLogo.png`) for Windows Explorer and MSIX.
- Added Windows-compliant Default PDF App prompt and installer registration.
- Added optional 10th-day Buy Me a Coffee support prompt, animated coffee button, and updated `PRIVACY.md`.

## [1.5.0] — 2026-12-10
- Redesigned Word-inspired smooth Fluent Ribbon UI, rounded dropdown menus, centered search pill, and 50%–250% Zoom Slider.
- Added live Light Mode & Dark Mode switching across all windows and dialogs.
- Added optional local AutoSave snapshots with configurable intervals (`1–15` min).
- Added interactive Select & Edit Text tool and permanent Unicode escape encoding fix.

## [1.4.0] — 2026-12-09
- Added bidirectional Office & Image conversions (Word, Excel, PowerPoint, Images <-> PDF).
- Added Update, Restructure & Organize Pages dialog and Microsoft Store MSIX environment detection.
